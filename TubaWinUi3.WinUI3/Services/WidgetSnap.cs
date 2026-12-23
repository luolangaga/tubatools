using Windows.Graphics;

namespace TubaWinUi3.Services;

// All geometry in this gesture is in ONE coordinate system (native screen pixels
// on desktop). DIP thresholds are converted only once per monitor. Nothing is
// persisted during tracking; a raw, unsnapped pointer feeds every frame.
internal sealed class WidgetSnap
{
    internal enum Relation { Edge, Center, Gutter, EqualGap, SameSize, Grid }
    internal readonly record struct Ruler(int A,int B,int Cross);
    internal readonly record struct Guide(Relation Kind, int Coordinate, int Start, int End, int Measure,
        Ruler? First=null,Ruler? Second=null);
    internal readonly record struct Result(RectInt32 Bounds, Guide? X, Guide? Y);
    private readonly record struct Interval(int A,int B,int Lo,int Hi);
    private readonly record struct Gap(Interval First, Interval Next);
    private readonly record struct Match(int Position, Guide Guide, double Score);
    private readonly Interval[] _xs, _ys;
    private readonly Gap[] _xGaps, _yGaps;
    private Match? _heldX, _heldY;

    internal WidgetSnap(IEnumerable<RectInt32> neighbours)
    {
        var items = neighbours.Where(r => r.Width > 0 && r.Height > 0).ToArray();
        _xs = items.Select(r => new Interval(r.X,r.X+r.Width,r.Y,r.Y+r.Height)).OrderBy(i=>i.A).ToArray();
        _ys = items.Select(r => new Interval(r.Y,r.Y+r.Height,r.X,r.X+r.Width)).OrderBy(i=>i.A).ToArray();
        // Pairs are computed once, not quadratically for each pointer event.
        static Gap[] Adjacent(Interval[] v)
        {
            var result = new List<Gap>();
            for (int i=0; i<v.Length; ++i)
                for (int j=i+1; j<v.Length; ++j)
                    if (v[j].A >= v[i].B && Math.Min(v[i].Hi,v[j].Hi) > Math.Max(v[i].Lo,v[j].Lo))
                    { result.Add(new(v[i],v[j])); break; }
            return result.ToArray();
        }
        _xGaps=Adjacent(_xs); _yGaps=Adjacent(_ys);
    }

    internal void Release() { _heldX = _heldY = null; }

    internal Result Apply(RectInt32 raw, RectInt32 work, double dpi, int gutter, bool resize,
        bool bypass, bool gridOnly, int minW = 1, int minH = 1)
    {
        var x = Axis(raw.X,raw.Width,raw.Y,raw.Height,work.X,work.Width,work.Y,work.Height,minW,
            _xs,_xGaps,dpi,gutter,resize,bypass,gridOnly,ref _heldX);
        var y = Axis(raw.Y,raw.Height,raw.X,raw.Width,work.Y,work.Height,work.X,work.Width,minH,
            _ys,_yGaps,dpi,gutter,resize,bypass,gridOnly,ref _heldY);
        var bounds = resize ? new RectInt32(raw.X,raw.Y,x.Item1-raw.X,y.Item1-raw.Y) :
            new RectInt32(x.Item1,y.Item1,raw.Width,raw.Height);
        return new(bounds,x.Item2,y.Item2);
    }

    private static (int,Guide?) Axis(int near,int span,int cross,int crossSpan,int area,int areaSpan,int crossArea,int crossSize,
        int minSpan,Interval[] items,Gap[] gaps,double dpi,int gutter,bool resize,bool bypass,bool gridOnly,ref Match? held)
    {
        int raw = resize ? near+span : near;
        int hi = resize ? area+areaSpan : area+areaSpan-span;
        int lo = resize ? near+Math.Max(1,minSpan) : area;
        hi=Math.Max(lo,hi);
        if (bypass) { held=null; return (Math.Clamp(raw,lo,hi),null); }
        var prior=held;
        Match? best=null, sticky=null;
        double acquire=Math.Max(1,6*dpi), release=11*dpi;
        int crossFar=cross+crossSpan;
        void Offer(int position,int line,int lineStart,int lineEnd,Relation kind,int measure=0,double weight=0,Ruler? first=null,Ruler? second=null)
        {
            if (position<lo || position>hi) return;
            var dist=Math.Abs((long)position-raw);
            bool same=prior is { } old && old.Position==position && old.Guide.Kind==kind && old.Guide.Coordinate==line;
            double radius=kind==Relation.Grid && !gridOnly ? 1.3*dpi : acquire;
            if (same) radius=kind==Relation.Grid && !gridOnly ? 2.4*dpi : release;
            if (dist>radius && !(gridOnly && kind==Relation.Grid)) return;
            var guide=new Guide(kind,line,Math.Max(crossArea,Math.Min(cross,lineStart)),
                Math.Min(crossArea+crossSize,Math.Max(crossFar,lineEnd)),measure,first,second);
            var m=new Match(position,guide,dist/dpi+weight);
            if (same) sticky=m;
            if (best==null || m.Score<best.Value.Score) best=m;
        }
        int quantum=Math.Max(1,(int)Math.Round(8*dpi));
        // Grid sizes are measured from the fixed corner; positions from monitor origin.
        int zero=resize?near:area;
        int grid=zero+(int)Math.Round((raw-zero)/(double)quantum)*quantum;
        Offer(grid,grid,cross,crossFar,Relation.Grid,quantum,5);
        if (!gridOnly)
        {
            void Ref(Interval r,bool screen)
            {
                int s=r.A,e=r.B,c=s+(e-s)/2;
                if (!screen && (e<=area || s>=area+areaSpan || r.Hi<=crossArea || r.Lo>=crossArea+crossSize)) return;
                int gap=Math.Max(0,Math.Max(r.Lo-crossFar,cross-r.Hi));
                if (!screen && gap>Math.Max(96*dpi,Math.Min(crossSize*.4,crossSpan*2))) return;
                double penalty=screen?.8:Math.Min(1.5,gap/(180*dpi));
                int low=screen?cross:r.Lo,high=screen?crossFar:r.Hi;
                int crossMid=cross+crossSpan/2, otherMid=r.Lo+(r.Hi-r.Lo)/2;
                int track=Math.Max(cross,r.Lo)+(Math.Min(crossFar,r.Hi)-Math.Max(cross,r.Lo))/2;
                if (gap>0) track=crossMid;
                if (resize)
                {
                    Offer(e,e,low,high,Relation.Edge,0,penalty);
                    Offer(s,s,low,high,Relation.Edge,0,penalty+.2);
                    Offer(c,c,low,high,Relation.Center,0,penalty+.8);
                    if (!screen)
                    {
                        Offer(near+e-s,near+e-s,low,high,Relation.SameSize,e-s,penalty-.7,new(near,near+e-s,crossMid),new(s,e,otherMid));
                        Offer(s-gutter,s-gutter,low,high,Relation.Gutter,gutter,penalty+.3,new(s-gutter,s,track));
                    }
                }
                else
                {
                    Offer(s,s,low,high,Relation.Edge,0,penalty);
                    Offer(e-span,e,low,high,Relation.Edge,0,penalty);
                    Offer(c-span/2,c,low,high,Relation.Center,0,penalty+.1);
                    if (!screen)
                    {
                        Offer(e,e,low,high,Relation.Edge,0,penalty+.5);
                        Offer(s-span,s,low,high,Relation.Edge,0,penalty+.5);
                        Offer(e+gutter,e+gutter,low,high,Relation.Gutter,gutter,penalty,new(e,e+gutter,track));
                        Offer(s-gutter-span,s-gutter,low,high,Relation.Gutter,gutter,penalty,new(s-gutter,s,track));
                    }
                }
            }
            Ref(new(area,area+areaSpan,crossArea,crossArea+crossSize),true);
            foreach(var r in items) Ref(r,false);
            if (!resize) foreach (var pair in gaps)
            {
                var a=pair.First; var b=pair.Next;
                if (a.B<area || b.A>area+areaSpan || Math.Min(crossFar,Math.Min(a.Hi,b.Hi))<=Math.Max(cross,Math.Max(a.Lo,b.Lo))) continue;
                int trackLo=Math.Max(cross,Math.Max(a.Lo,b.Lo)),trackHi=Math.Min(crossFar,Math.Min(a.Hi,b.Hi));
                int track=trackLo+(trackHi-trackLo)/2;
                int distance=b.A-a.B;
                if (distance>=span)
                {
                    int half=(distance-span)/2;
                    Offer(a.B+half,a.B+half,Math.Min(a.Lo,b.Lo),Math.Max(a.Hi,b.Hi),Relation.EqualGap,half,-.7,new(a.B,a.B+half,track),new(a.B+half+span,b.A,track));
                }
                if (distance>0 && distance<=160*dpi)
                {
                    Offer(b.B+distance,b.B+distance,a.Lo,b.Hi,Relation.EqualGap,distance,-.4,new(b.B,b.B+distance,track),new(a.B,b.A,track));
                    Offer(a.A-distance-span,a.A-distance,a.Lo,b.Hi,Relation.EqualGap,distance,-.4,new(a.A-distance,a.A,track),new(a.B,b.A,track));
                }
            }
        }
        held=sticky??best;
        return held is { } m ? (m.Position,m.Guide) : (Math.Clamp(raw,lo,hi),null);
    }
}

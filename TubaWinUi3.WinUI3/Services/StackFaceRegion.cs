using System.Runtime.InteropServices;

namespace TubaWinUi3.Services;

// Client-pixel coverage of ONE painted card. A fan is NOT a rectangular window:
// neither the unoccupied neighbor slot nor the gaps between faces cover Explorer.
internal readonly record struct StackFacePixels(int L,int T,int R,int B,int Radius,int Angle10)
{
    internal static StackFacePixels At(double cx,double cy,double w,double h,double radius,double angle)=>
        new((int)Math.Ceiling(cx-w/2),(int)Math.Ceiling(cy-h/2),(int)Math.Floor(cx+w/2),(int)Math.Floor(cy+h/2),
            Math.Max(0,(int)Math.Ceiling(radius)),(int)Math.Round(angle*10));
}

internal static class StackFaceRegion
{
    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { internal int X,Y; }
    [DllImport("gdi32.dll")] private static extern nint CreateRectRgn(int l,int t,int r,int b);
    [DllImport("gdi32.dll")] private static extern nint CreateRoundRectRgn(int l,int t,int r,int b,int d,int e);
    [DllImport("gdi32.dll")] private static extern unsafe nint CreatePolygonRgn(NativePoint* p,int count,int mode);
    [DllImport("gdi32.dll")] private static extern int CombineRgn(nint dest,nint a,nint b,int mode);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint obj);
    [DllImport("user32.dll")] private static extern int SetWindowRgn(nint hwnd,nint region,bool redraw);
    private static unsafe nint Face(StackFacePixels f,int x,int y)
    {
        int l=x+f.L,t=y+f.T,r=x+f.R,b=y+f.B;
        int radius=Math.Min(f.Radius,Math.Min(r-l,b-t)/2);
        if(f.Angle10==0)return CreateRoundRectRgn(l,t,r+1,b+1,2*radius,2*radius);
        // Entry/exit of the insertion carousel can tilt a card. An axis-aligned
        // bounding box would leave white triangles outside its rotated corners.
        double cx=(l+r)*.5,cy=(t+b)*.5,a=f.Angle10*Math.PI/1800,cos=Math.Cos(a),sin=Math.Sin(a);
        const int samples=10;
        NativePoint* points=stackalloc NativePoint[4*(samples+1)];int n=0;
        for(int corner=0;corner<4;corner++)
        {
            double ox=corner==0||corner==3?r-radius:l+radius,oy=corner<2?b-radius:t+radius;
            for(int i=0;i<=samples;i++)
            {
                double angle=(corner+i/(double)samples)*Math.PI/2;
                double dx=ox+radius*Math.Cos(angle)-cx,dy=oy+radius*Math.Sin(angle)-cy;
                points[n++]=new(){X=(int)Math.Round(cx+dx*cos-dy*sin),Y=(int)Math.Round(cy+dx*sin+dy*cos)};
            }
        }
        return CreatePolygonRgn(points,n,2);
    }

    internal static bool Apply(nint hwnd,int x,int y,int width,int height,ReadOnlySpan<StackFacePixels> faces,bool repaint=true)
    {
        nint all=0;
        try
        {
            bool needsViewport=false;
            foreach(var face in faces)
            {
                if(face.R<=face.L || face.B<=face.T)continue;
                needsViewport|=face.Angle10!=0 || face.L<0 || face.T<0 || face.R>=width || face.B>=height;
                var mask=Face(face,x,y);if(mask==0)return false;
                if(all==0){all=mask;continue;}
                try{if(CombineRgn(all,all,mask,2)==0)return false;}finally{DeleteObject(mask);}
            }
            if(all==0){all=CreateRectRgn(0,0,0,0);if(all==0)return false;}
            if(needsViewport)
            {
                var viewport=CreateRectRgn(x,y,x+width,y+height);if(viewport==0)return false;
                try{if(CombineRgn(all,all,viewport,1)==0)return false;}finally{DeleteObject(viewport);}
            }
            // During a compositor animation the XAML content is already invalidated by
            // its independent transforms. Forcing a synchronous GDI redraw for each
            // region is redundant and can stall the UI. Final/handoff masks repaint.
            if(SetWindowRgn(hwnd,all,repaint)==0)return false;
            all=0;return true; // USER32 owns the union; only scratch HRGNs are deleted.
        }
        finally{if(all!=0)DeleteObject(all);}
    }
}

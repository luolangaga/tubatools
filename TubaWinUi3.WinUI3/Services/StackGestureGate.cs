namespace TubaWinUi3.Services;

// Pure input policy. Contact/wheel packets are not page commands. Remember both
// precise-source packets and synthetic 120-unit packets within the same gesture.
internal sealed class StackGestureGate
{
    private long _last=-2000, _lastFire=-2000, _lastHorizontal=-2000;
    private int _sum, _direction, _horizontalAmount, _quietPackets, _reverse;
    private bool _precise, _fired;
    private int _previous, _steadyDistance, _heldDistance;

    internal void Horizontal(int delta,long now)
    {
        _lastHorizontal=now;
        _horizontalAmount=(int)Math.Min(480,Math.Abs((long)delta));
    }

    internal int Wheel(int delta,long now,bool touchpad,bool knownMouse=false)
    {
        if(delta==0)return 0;
        int sign=Math.Sign(delta), amount=(int)Math.Min(480,Math.Abs((long)delta));
        if(now-_lastHorizontal is >=0 and <=32 && amount<=_horizontalAmount)return 0;
        long gap=now-_last;
        _last=now;
        bool fresh=gap<0 || gap>=100;
        if(fresh)_precise=false;
        // Some drivers promote touchpad events to mouse wheel packets. Once
        // identified, keep the entire burst precise, including synthetic detents.
        // Win32 can report an unidentified source even for a normal mouse.
        // A complete unambiguous detent is independent of its arrival interval.
        // A fractional or promoted multi-detent burst retains touchpad semantics.
        _precise |= touchpad || amount%120!=0 || fresh && amount>120;
        bool detent=!_precise && amount==120;
        bool steady=!fresh && sign==_direction && amount>=5 &&
            Math.Abs(amount-_previous)<=Math.Max(1,_previous/8);
        _steadyDistance=steady ? Math.Min(1024,_steadyDistance+amount) : 0;
        _previous=amount;
        // A held active scroll can have no quiet packets at all. Use distance
        // and time since the last emitted page, never time since the last packet.
        _heldDistance=_fired && !fresh && sign==_direction ? Math.Min(2048,_heldDistance+amount) : 0;
        bool sustained=_fired && (_steadyDistance>=200 && now-_lastFire>=(amount>=120 ? 640 : 360) ||
            _heldDistance>=(amount<5 ? 480 : 360) && now-_lastFire>=(amount<5 ? 900 : amount>=120 ? 800 : 520));

        // A flick and its inertia are one command. Only a pause, a reversal or
        // a sustained quiet tail followed by renewed effort starts another.
        bool renewed=_quietPackets>=3 && now-_lastFire>=220 && amount>=12;
        if(!fresh && _fired && sign!=_direction)
        {
            // Do not let one opposite-sign jitter packet release the original swipe.
            _reverse+=amount;
            if(_reverse<120)return 0;
            amount=_reverse;
        }
        _reverse=0;
        if(fresh || sign!=_direction || renewed || sustained || detent)
        {
            _sum=sustained ? Math.Max(0,120-amount) : 0;
            _quietPackets=0;
            _fired=false;
        }
        _direction=sign;
        if(_fired)
        {
            _quietPackets=amount<=4 ? Math.Min(3,_quietPackets+1) : 0;
            return 0;
        }
        _sum+=amount;
        if(_sum<120)return 0;
        _fired=true;
        _lastFire=now;
        _steadyDistance=_heldDistance=0;
        return -sign;
    }
    internal static int Drag(double dx,double dy,double threshold,ref bool fired)
    {
        if(fired || Math.Abs(dy)<threshold || Math.Abs(dy)<1.8*Math.Abs(dx)) return 0;
        fired=true; return dy<0?1:-1;
    }
}

// The island and routed handlers can see the same physical input packet.
// Deduplicate by device/frame/timestamp/delta, not by hovered element or time gap.
internal sealed class StackWheelPackets
{
    private (uint Pointer,uint Frame,ulong Stamp,int Delta)? _last;
    internal bool First(uint pointer,uint frame,ulong stamp,int delta)
    {
        var key=(pointer,frame,stamp,delta);
        if(_last==key)return false;
        _last=key;return true;
    }
}

// No native pointer references. Release arms a drop; an ignored automatic
// CaptureLost cannot submit it again, but an actual Cancel can still win.
internal sealed class StackTearPhase
{
    private enum State { Tracking, Released, Cancelled, Drained }
    private State _state;
    internal bool Ending=>_state!=State.Tracking;
    internal bool Cancelled=>_state==State.Cancelled;
    internal bool Release()
    {
        if(_state!=State.Tracking) return false;
        _state=State.Released; return true;
    }
    internal bool Cancel()
    {
        if(_state is State.Cancelled or State.Drained) return false;
        _state=State.Cancelled; return true;
    }
    internal bool Drain()
    {
        if(_state==State.Drained) return false;
        _state=State.Drained; return true;
    }
}

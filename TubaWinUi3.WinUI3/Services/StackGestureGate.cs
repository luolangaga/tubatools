namespace TubaWinUi3.Services;

// Pure input policy. Contact/wheel packets are not page commands. Remember both
// precise-source packets and synthetic 120-unit packets within the same gesture.
internal sealed class StackGestureGate
{
    private long _last=-2000, _lastFire=-2000;
    private int _sum,_direction,_amount,_tailStart,_mouseRemainder;
    private bool _precise,_latched,_tailProbe;
    internal int Wheel(int delta,long now,bool touchpad,bool knownMouse=false)
    {
        if(delta==0)return 0;
        int sign=Math.Sign(delta),amount=(int)Math.Min(480,Math.Abs((long)delta));
        long gap=now-_last;
        if(!touchpad && knownMouse)
        {
            // A wheel notch is not a trackpad contact. No hover transition or
            // timeout is required between consecutive mechanical detents.
            if(gap<0 || gap>550 || Math.Sign(_mouseRemainder)!=sign)_mouseRemainder=0;
            _mouseRemainder+=sign*amount;int steps=_mouseRemainder/120;_mouseRemainder%=120;
            _last=now;_direction=sign;_amount=amount;
            if(steps!=0){_lastFire=now;_latched=true;}
            _precise=_tailProbe=false;return -steps;
        }
        _mouseRemainder=0;
        if(gap>=170 || gap<0)
        {
            // Start a new swipe while staying over the very same card. A late,
            // decreasing residual packet is only a tail candidate; fresh renewed
            // acceleration must unlock it instead of latching the entire swipe.
            _tailProbe=_precise && _latched && sign==_direction && gap<430 && gap>=0 &&
                amount<=16 && amount<_amount && now-_lastFire<1250;
            _tailStart=amount;_sum=0;_latched=_tailProbe;_precise=_tailProbe;
        }
        if(_tailProbe && (sign!=_direction || amount>=_tailStart*2+2))
        {_tailProbe=false;_latched=false;_sum=0;}
        _last=now;_amount=amount;
        _precise |= touchpad || amount%120!=0;
        if(!_precise){_direction=sign;_lastFire=now;_latched=true;return -sign*Math.Max(1,amount/120);}
        if(_latched)return 0;
        if(sign!=_direction){_direction=sign;_sum=0;}
        _sum+=amount;if(_sum<144)return 0;
        _latched=true;_lastFire=now;return -sign;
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

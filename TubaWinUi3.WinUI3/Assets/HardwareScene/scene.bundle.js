(()=>{var fs={LEFT:0,MIDDLE:1,RIGHT:2,ROTATE:0,DOLLY:1,PAN:2},ps={ROTATE:0,PAN:1,DOLLY_PAN:2,DOLLY_ROTATE:3},Md=0,ch=1,Sd=2;var ms=1,bd=2,Ir=3,di=0,Un=1,Ri=2,Ci=0,Lr=1,hh=2,uh=3,dh=4,Ed=5;var Os=100,Td=101,wd=102,Ad=103,Rd=104,Cd=200,Pd=201,Id=202,Ld=203,fh=204,ph=205,Dd=206,Ud=207,Nd=208,Fd=209,Od=210,Bd=211,zd=212,kd=213,Hd=214,Ia=0,La=1,Da=2,fr=3,Ua=4,Na=5,Fa=6,Oa=7,mh=0,Vd=1,Gd=2,Yn=0,gh=1,_h=2,xh=3,yh=4,vh=5,Mh=6,Sh=7;var bh=300,gs=301,Bs=302,fl=303,pl=304,Io=306,Ba=1e3,yi=1001,za=1002,Ke=1003,Wd=1004;var Lo=1005;var tn=1006,ml=1007;var Pi=1008;var zn=1009,Eh=1010,Th=1011,Dr=1012,gl=1013,fi=1014,ti=1015,pi=1016,_l=1017,xl=1018,Ur=1020,wh=35902,Ah=35899,Rh=1021,Ch=1022,ei=1023,Mi=1026,_s=1027,Nr=1028,yl=1029,xs=1030,vl=1031;var Ml=1033,Do=33776,Uo=33777,No=33778,Fo=33779,Sl=35840,bl=35841,El=35842,Tl=35843,wl=36196,Al=37492,Rl=37496,Cl=37488,Pl=37489,Oo=37490,Il=37491,Ll=37808,Dl=37809,Ul=37810,Nl=37811,Fl=37812,Ol=37813,Bl=37814,zl=37815,kl=37816,Hl=37817,Vl=37818,Gl=37819,Wl=37820,Xl=37821,ql=36492,Yl=36494,Zl=36495,Jl=36283,$l=36284,Bo=36285,Kl=36286;var so=2300,ka=2301,Ra=2302,Kc=2303,jc=2400,Qc=2401,th=2402;var Xd=3200;var zo=0,qd=1,Yi="",Te="srgb",ro="srgb-linear",oo="linear",we="srgb";var Ca=7680;var Yd=519,Zd=512,Jd=513,$d=514,jl=515,Kd=516,jd=517,Ql=518,Qd=519,tf=35044,ko=35048;var Ph="300 es",ci=2e3,pr=2001;function Bp(n){for(let t=n.length-1;t>=0;--t)if(n[t]>=65535)return!0;return!1}function zp(n){return ArrayBuffer.isView(n)&&!(n instanceof DataView)}function mr(n){return document.createElementNS("http://www.w3.org/1999/xhtml",n)}function ef(){let n=mr("canvas");return n.style.display="block",n}var ku={},gr=null;function Ih(...n){let t="THREE."+n.shift();gr?gr("log",t,...n):console.log(t,...n)}function nf(n){let t=n[0];if(typeof t=="string"&&t.startsWith("TSL:")){let e=n[1];e&&e.isStackTrace?n[0]+=" "+e.getLocation():n[1]='Stack trace not available. Enable "THREE.Node.captureStackTrace" to capture stack traces.'}return n}function Yt(...n){n=nf(n);let t="THREE."+n.shift();if(gr)gr("warn",t,...n);else{let e=n[0];e&&e.isStackTrace?console.warn(e.getError(t)):console.warn(t,...n)}}function Jt(...n){n=nf(n);let t="THREE."+n.shift();if(gr)gr("error",t,...n);else{let e=n[0];e&&e.isStackTrace?console.error(e.getError(t)):console.error(t,...n)}}function Ps(...n){let t=n.join(" ");t in ku||(ku[t]=!0,Yt(...n))}function sf(n,t,e){return new Promise(function(i,s){function r(){switch(n.clientWaitSync(t,n.SYNC_FLUSH_COMMANDS_BIT,0)){case n.WAIT_FAILED:s();break;case n.TIMEOUT_EXPIRED:setTimeout(r,e);break;default:i()}}setTimeout(r,e)})}var rf={[Ia]:La,[Da]:Fa,[Ua]:Oa,[fr]:Na,[La]:Ia,[Fa]:Da,[Oa]:Ua,[Na]:fr},hi=class{addEventListener(t,e){this._listeners===void 0&&(this._listeners={});let i=this._listeners;i[t]===void 0&&(i[t]=[]),i[t].indexOf(e)===-1&&i[t].push(e)}hasEventListener(t,e){let i=this._listeners;return i===void 0?!1:i[t]!==void 0&&i[t].indexOf(e)!==-1}removeEventListener(t,e){let i=this._listeners;if(i===void 0)return;let s=i[t];if(s!==void 0){let r=s.indexOf(e);r!==-1&&s.splice(r,1)}}dispatchEvent(t){let e=this._listeners;if(e===void 0)return;let i=e[t.type];if(i!==void 0){t.target=this;let s=i.slice(0);for(let r=0,o=s.length;r<o;r++)s[r].call(this,t);t.target=null}}},yn=["00","01","02","03","04","05","06","07","08","09","0a","0b","0c","0d","0e","0f","10","11","12","13","14","15","16","17","18","19","1a","1b","1c","1d","1e","1f","20","21","22","23","24","25","26","27","28","29","2a","2b","2c","2d","2e","2f","30","31","32","33","34","35","36","37","38","39","3a","3b","3c","3d","3e","3f","40","41","42","43","44","45","46","47","48","49","4a","4b","4c","4d","4e","4f","50","51","52","53","54","55","56","57","58","59","5a","5b","5c","5d","5e","5f","60","61","62","63","64","65","66","67","68","69","6a","6b","6c","6d","6e","6f","70","71","72","73","74","75","76","77","78","79","7a","7b","7c","7d","7e","7f","80","81","82","83","84","85","86","87","88","89","8a","8b","8c","8d","8e","8f","90","91","92","93","94","95","96","97","98","99","9a","9b","9c","9d","9e","9f","a0","a1","a2","a3","a4","a5","a6","a7","a8","a9","aa","ab","ac","ad","ae","af","b0","b1","b2","b3","b4","b5","b6","b7","b8","b9","ba","bb","bc","bd","be","bf","c0","c1","c2","c3","c4","c5","c6","c7","c8","c9","ca","cb","cc","cd","ce","cf","d0","d1","d2","d3","d4","d5","d6","d7","d8","d9","da","db","dc","dd","de","df","e0","e1","e2","e3","e4","e5","e6","e7","e8","e9","ea","eb","ec","ed","ee","ef","f0","f1","f2","f3","f4","f5","f6","f7","f8","f9","fa","fb","fc","fd","fe","ff"],Hu=1234567,to=Math.PI/180,_r=180/Math.PI;function zs(){let n=Math.random()*4294967295|0,t=Math.random()*4294967295|0,e=Math.random()*4294967295|0,i=Math.random()*4294967295|0;return(yn[n&255]+yn[n>>8&255]+yn[n>>16&255]+yn[n>>24&255]+"-"+yn[t&255]+yn[t>>8&255]+"-"+yn[t>>16&15|64]+yn[t>>24&255]+"-"+yn[e&63|128]+yn[e>>8&255]+"-"+yn[e>>16&255]+yn[e>>24&255]+yn[i&255]+yn[i>>8&255]+yn[i>>16&255]+yn[i>>24&255]).toLowerCase()}function ne(n,t,e){return Math.max(t,Math.min(e,n))}function Lh(n,t){return(n%t+t)%t}function kp(n,t,e,i,s){return i+(n-t)*(s-i)/(e-t)}function Hp(n,t,e){return n!==t?(e-n)/(t-n):0}function eo(n,t,e){return(1-e)*n+e*t}function Vp(n,t,e,i){return eo(n,t,1-Math.exp(-e*i))}function Gp(n,t=1){return t-Math.abs(Lh(n,t*2)-t)}function Wp(n,t,e){return n<=t?0:n>=e?1:(n=(n-t)/(e-t),n*n*(3-2*n))}function Xp(n,t,e){return n<=t?0:n>=e?1:(n=(n-t)/(e-t),n*n*n*(n*(n*6-15)+10))}function qp(n,t){return n+Math.floor(Math.random()*(t-n+1))}function Yp(n,t){return n+Math.random()*(t-n)}function Zp(n){return n*(.5-Math.random())}function Jp(n){n!==void 0&&(Hu=n);let t=Hu+=1831565813;return t=Math.imul(t^t>>>15,t|1),t^=t+Math.imul(t^t>>>7,t|61),((t^t>>>14)>>>0)/4294967296}function $p(n){return n*to}function Kp(n){return n*_r}function jp(n){return n>0&&Number.isInteger(n)&&2**Math.round(Math.log2(n))===n}function Qp(n){return Math.pow(2,Math.ceil(Math.log(n)/Math.LN2))}function t0(n){return Math.pow(2,Math.floor(Math.log(n)/Math.LN2))}function e0(n,t,e,i,s){let r=Math.cos,o=Math.sin,a=r(e/2),l=o(e/2),c=r((t+i)/2),h=o((t+i)/2),u=r((t-i)/2),d=o((t-i)/2),f=r((i-t)/2),p=o((i-t)/2);switch(s){case"XYX":n.set(a*h,l*u,l*d,a*c);break;case"YZY":n.set(l*d,a*h,l*u,a*c);break;case"ZXZ":n.set(l*u,l*d,a*h,a*c);break;case"XZX":n.set(a*h,l*p,l*f,a*c);break;case"YXY":n.set(l*f,a*h,l*p,a*c);break;case"ZYZ":n.set(l*p,l*f,a*h,a*c);break;default:Yt("MathUtils: .setQuaternionFromProperEuler() encountered an unknown order: "+s)}}function ur(n,t){switch(t.constructor){case Float32Array:return n;case Uint32Array:return n/4294967295;case Uint16Array:return n/65535;case Uint8Array:case Uint8ClampedArray:return n/255;case Int32Array:return Math.max(n/2147483647,-1);case Int16Array:return Math.max(n/32767,-1);case Int8Array:return Math.max(n/127,-1);default:throw new Error("THREE.MathUtils: Invalid component type.")}}function Ln(n,t){switch(t.constructor){case Float32Array:return n;case Uint32Array:return Math.round(n*4294967295);case Uint16Array:return Math.round(n*65535);case Uint8Array:case Uint8ClampedArray:return Math.round(n*255);case Int32Array:return Math.round(n*2147483647);case Int16Array:return Math.round(n*32767);case Int8Array:return Math.round(n*127);default:throw new Error("THREE.MathUtils: Invalid component type.")}}var ke={DEG2RAD:to,RAD2DEG:_r,generateUUID:zs,clamp:ne,euclideanModulo:Lh,mapLinear:kp,inverseLerp:Hp,lerp:eo,damp:Vp,pingpong:Gp,smoothstep:Wp,smootherstep:Xp,randInt:qp,randFloat:Yp,randFloatSpread:Zp,seededRandom:Jp,degToRad:$p,radToDeg:Kp,isPowerOfTwo:jp,ceilPowerOfTwo:Qp,floorPowerOfTwo:t0,setQuaternionFromProperEuler:e0,normalize:Ln,denormalize:ur},at=class n{static{n.prototype.isVector2=!0}constructor(t=0,e=0){this.x=t,this.y=e}get width(){return this.x}set width(t){this.x=t}get height(){return this.y}set height(t){this.y=t}set(t,e){return this.x=t,this.y=e,this}setScalar(t){return this.x=t,this.y=t,this}setX(t){return this.x=t,this}setY(t){return this.y=t,this}setComponent(t,e){switch(t){case 0:this.x=e;break;case 1:this.y=e;break;default:throw new Error("THREE.Vector2: index is out of range: "+t)}return this}getComponent(t){switch(t){case 0:return this.x;case 1:return this.y;default:throw new Error("THREE.Vector2: index is out of range: "+t)}}clone(){return new this.constructor(this.x,this.y)}copy(t){return this.x=t.x,this.y=t.y,this}add(t){return this.x+=t.x,this.y+=t.y,this}addScalar(t){return this.x+=t,this.y+=t,this}addVectors(t,e){return this.x=t.x+e.x,this.y=t.y+e.y,this}addScaledVector(t,e){return this.x+=t.x*e,this.y+=t.y*e,this}sub(t){return this.x-=t.x,this.y-=t.y,this}subScalar(t){return this.x-=t,this.y-=t,this}subVectors(t,e){return this.x=t.x-e.x,this.y=t.y-e.y,this}multiply(t){return this.x*=t.x,this.y*=t.y,this}multiplyScalar(t){return this.x*=t,this.y*=t,this}divide(t){return this.x/=t.x,this.y/=t.y,this}divideScalar(t){return this.multiplyScalar(1/t)}applyMatrix3(t){let e=this.x,i=this.y,s=t.elements;return this.x=s[0]*e+s[3]*i+s[6],this.y=s[1]*e+s[4]*i+s[7],this}min(t){return this.x=Math.min(this.x,t.x),this.y=Math.min(this.y,t.y),this}max(t){return this.x=Math.max(this.x,t.x),this.y=Math.max(this.y,t.y),this}clamp(t,e){return this.x=ne(this.x,t.x,e.x),this.y=ne(this.y,t.y,e.y),this}clampScalar(t,e){return this.x=ne(this.x,t,e),this.y=ne(this.y,t,e),this}clampLength(t,e){let i=this.length();return this.divideScalar(i||1).multiplyScalar(ne(i,t,e))}floor(){return this.x=Math.floor(this.x),this.y=Math.floor(this.y),this}ceil(){return this.x=Math.ceil(this.x),this.y=Math.ceil(this.y),this}round(){return this.x=Math.round(this.x),this.y=Math.round(this.y),this}roundToZero(){return this.x=Math.trunc(this.x),this.y=Math.trunc(this.y),this}negate(){return this.x=-this.x,this.y=-this.y,this}dot(t){return this.x*t.x+this.y*t.y}cross(t){return this.x*t.y-this.y*t.x}lengthSq(){return this.x*this.x+this.y*this.y}length(){return Math.sqrt(this.x*this.x+this.y*this.y)}manhattanLength(){return Math.abs(this.x)+Math.abs(this.y)}normalize(){return this.divideScalar(this.length()||1)}angle(){return Math.atan2(-this.y,-this.x)+Math.PI}angleTo(t){let e=Math.sqrt(this.lengthSq()*t.lengthSq());if(e===0)return Math.PI/2;let i=this.dot(t)/e;return Math.acos(ne(i,-1,1))}distanceTo(t){return Math.sqrt(this.distanceToSquared(t))}distanceToSquared(t){let e=this.x-t.x,i=this.y-t.y;return e*e+i*i}manhattanDistanceTo(t){return Math.abs(this.x-t.x)+Math.abs(this.y-t.y)}setLength(t){return this.normalize().multiplyScalar(t)}lerp(t,e){return this.x+=(t.x-this.x)*e,this.y+=(t.y-this.y)*e,this}lerpVectors(t,e,i){return this.x=t.x+(e.x-t.x)*i,this.y=t.y+(e.y-t.y)*i,this}equals(t){return t.x===this.x&&t.y===this.y}fromArray(t,e=0){return this.x=t[e],this.y=t[e+1],this}toArray(t=[],e=0){return t[e]=this.x,t[e+1]=this.y,t}fromBufferAttribute(t,e){return this.x=t.getX(e),this.y=t.getY(e),this}rotateAround(t,e){let i=Math.cos(e),s=Math.sin(e),r=this.x-t.x,o=this.y-t.y;return this.x=r*i-o*s+t.x,this.y=r*s+o*i+t.y,this}random(){return this.x=Math.random(),this.y=Math.random(),this}*[Symbol.iterator](){yield this.x,yield this.y}},Mn=class{constructor(t=0,e=0,i=0,s=1){this.isQuaternion=!0,this._x=t,this._y=e,this._z=i,this._w=s}static slerpFlat(t,e,i,s,r,o,a){let l=i[s+0],c=i[s+1],h=i[s+2],u=i[s+3],d=r[o+0],f=r[o+1],p=r[o+2],_=r[o+3];if(u!==_||l!==d||c!==f||h!==p){let m=l*d+c*f+h*p+u*_;m<0&&(d=-d,f=-f,p=-p,_=-_,m=-m);let g=1-a;if(m<.9995){let y=Math.acos(m),b=Math.sin(y);g=Math.sin(g*y)/b,a=Math.sin(a*y)/b,l=l*g+d*a,c=c*g+f*a,h=h*g+p*a,u=u*g+_*a}else{l=l*g+d*a,c=c*g+f*a,h=h*g+p*a,u=u*g+_*a;let y=1/Math.sqrt(l*l+c*c+h*h+u*u);l*=y,c*=y,h*=y,u*=y}}t[e]=l,t[e+1]=c,t[e+2]=h,t[e+3]=u}static multiplyQuaternionsFlat(t,e,i,s,r,o){let a=i[s],l=i[s+1],c=i[s+2],h=i[s+3],u=r[o],d=r[o+1],f=r[o+2],p=r[o+3];return t[e]=a*p+h*u+l*f-c*d,t[e+1]=l*p+h*d+c*u-a*f,t[e+2]=c*p+h*f+a*d-l*u,t[e+3]=h*p-a*u-l*d-c*f,t}get x(){return this._x}set x(t){this._x=t,this._onChangeCallback()}get y(){return this._y}set y(t){this._y=t,this._onChangeCallback()}get z(){return this._z}set z(t){this._z=t,this._onChangeCallback()}get w(){return this._w}set w(t){this._w=t,this._onChangeCallback()}set(t,e,i,s){return this._x=t,this._y=e,this._z=i,this._w=s,this._onChangeCallback(),this}clone(){return new this.constructor(this._x,this._y,this._z,this._w)}copy(t){return this._x=t.x,this._y=t.y,this._z=t.z,this._w=t.w,this._onChangeCallback(),this}setFromEuler(t,e=!0){let i=t._x,s=t._y,r=t._z,o=t._order,a=Math.cos,l=Math.sin,c=a(i/2),h=a(s/2),u=a(r/2),d=l(i/2),f=l(s/2),p=l(r/2);switch(o){case"XYZ":this._x=d*h*u+c*f*p,this._y=c*f*u-d*h*p,this._z=c*h*p+d*f*u,this._w=c*h*u-d*f*p;break;case"YXZ":this._x=d*h*u+c*f*p,this._y=c*f*u-d*h*p,this._z=c*h*p-d*f*u,this._w=c*h*u+d*f*p;break;case"ZXY":this._x=d*h*u-c*f*p,this._y=c*f*u+d*h*p,this._z=c*h*p+d*f*u,this._w=c*h*u-d*f*p;break;case"ZYX":this._x=d*h*u-c*f*p,this._y=c*f*u+d*h*p,this._z=c*h*p-d*f*u,this._w=c*h*u+d*f*p;break;case"YZX":this._x=d*h*u+c*f*p,this._y=c*f*u+d*h*p,this._z=c*h*p-d*f*u,this._w=c*h*u-d*f*p;break;case"XZY":this._x=d*h*u-c*f*p,this._y=c*f*u-d*h*p,this._z=c*h*p+d*f*u,this._w=c*h*u+d*f*p;break;default:Yt("Quaternion: .setFromEuler() encountered an unknown order: "+o)}return e===!0&&this._onChangeCallback(),this}setFromAxisAngle(t,e){let i=e/2,s=Math.sin(i);return this._x=t.x*s,this._y=t.y*s,this._z=t.z*s,this._w=Math.cos(i),this._onChangeCallback(),this}setFromRotationMatrix(t){let e=t.elements,i=e[0],s=e[4],r=e[8],o=e[1],a=e[5],l=e[9],c=e[2],h=e[6],u=e[10],d=i+a+u;if(d>0){let f=.5/Math.sqrt(d+1);this._w=.25/f,this._x=(h-l)*f,this._y=(r-c)*f,this._z=(o-s)*f}else if(i>a&&i>u){let f=2*Math.sqrt(1+i-a-u);this._w=(h-l)/f,this._x=.25*f,this._y=(s+o)/f,this._z=(r+c)/f}else if(a>u){let f=2*Math.sqrt(1+a-i-u);this._w=(r-c)/f,this._x=(s+o)/f,this._y=.25*f,this._z=(l+h)/f}else{let f=2*Math.sqrt(1+u-i-a);this._w=(o-s)/f,this._x=(r+c)/f,this._y=(l+h)/f,this._z=.25*f}return this._onChangeCallback(),this}setFromUnitVectors(t,e){let i=t.dot(e)+1;return i<1e-8?(i=0,Math.abs(t.x)>Math.abs(t.z)?(this._x=-t.y,this._y=t.x,this._z=0,this._w=i):(this._x=0,this._y=-t.z,this._z=t.y,this._w=i)):(this._x=t.y*e.z-t.z*e.y,this._y=t.z*e.x-t.x*e.z,this._z=t.x*e.y-t.y*e.x,this._w=i),this.normalize()}angleTo(t){return 2*Math.acos(Math.abs(ne(this.dot(t),-1,1)))}rotateTowards(t,e){let i=this.angleTo(t);if(i===0)return this;let s=Math.min(1,e/i);return this.slerp(t,s),this}identity(){return this.set(0,0,0,1)}invert(){return this.conjugate()}conjugate(){return this._x*=-1,this._y*=-1,this._z*=-1,this._onChangeCallback(),this}dot(t){return this._x*t._x+this._y*t._y+this._z*t._z+this._w*t._w}lengthSq(){return this._x*this._x+this._y*this._y+this._z*this._z+this._w*this._w}length(){return Math.sqrt(this._x*this._x+this._y*this._y+this._z*this._z+this._w*this._w)}normalize(){let t=this.length();return t===0?(this._x=0,this._y=0,this._z=0,this._w=1):(t=1/t,this._x=this._x*t,this._y=this._y*t,this._z=this._z*t,this._w=this._w*t),this._onChangeCallback(),this}multiply(t){return this.multiplyQuaternions(this,t)}premultiply(t){return this.multiplyQuaternions(t,this)}multiplyQuaternions(t,e){let i=t._x,s=t._y,r=t._z,o=t._w,a=e._x,l=e._y,c=e._z,h=e._w;return this._x=i*h+o*a+s*c-r*l,this._y=s*h+o*l+r*a-i*c,this._z=r*h+o*c+i*l-s*a,this._w=o*h-i*a-s*l-r*c,this._onChangeCallback(),this}slerp(t,e){let i=t._x,s=t._y,r=t._z,o=t._w,a=this.dot(t);a<0&&(i=-i,s=-s,r=-r,o=-o,a=-a);let l=1-e;if(a<.9995){let c=Math.acos(a),h=Math.sin(c);l=Math.sin(l*c)/h,e=Math.sin(e*c)/h,this._x=this._x*l+i*e,this._y=this._y*l+s*e,this._z=this._z*l+r*e,this._w=this._w*l+o*e,this._onChangeCallback()}else this._x=this._x*l+i*e,this._y=this._y*l+s*e,this._z=this._z*l+r*e,this._w=this._w*l+o*e,this.normalize();return this}slerpQuaternions(t,e,i){return this.copy(t).slerp(e,i)}random(){let t=2*Math.PI*Math.random(),e=2*Math.PI*Math.random(),i=Math.random(),s=Math.sqrt(1-i),r=Math.sqrt(i);return this.set(s*Math.sin(t),s*Math.cos(t),r*Math.sin(e),r*Math.cos(e))}equals(t){return t._x===this._x&&t._y===this._y&&t._z===this._z&&t._w===this._w}fromArray(t,e=0){return this._x=t[e],this._y=t[e+1],this._z=t[e+2],this._w=t[e+3],this._onChangeCallback(),this}toArray(t=[],e=0){return t[e]=this._x,t[e+1]=this._y,t[e+2]=this._z,t[e+3]=this._w,t}fromBufferAttribute(t,e){return this._x=t.getX(e),this._y=t.getY(e),this._z=t.getZ(e),this._w=t.getW(e),this._onChangeCallback(),this}toJSON(){return this.toArray()}_onChange(t){return this._onChangeCallback=t,this}_onChangeCallback(){}*[Symbol.iterator](){yield this._x,yield this._y,yield this._z,yield this._w}},D=class n{static{n.prototype.isVector3=!0}constructor(t=0,e=0,i=0){this.x=t,this.y=e,this.z=i}set(t,e,i){return i===void 0&&(i=this.z),this.x=t,this.y=e,this.z=i,this}setScalar(t){return this.x=t,this.y=t,this.z=t,this}setX(t){return this.x=t,this}setY(t){return this.y=t,this}setZ(t){return this.z=t,this}setComponent(t,e){switch(t){case 0:this.x=e;break;case 1:this.y=e;break;case 2:this.z=e;break;default:throw new Error("THREE.Vector3: index is out of range: "+t)}return this}getComponent(t){switch(t){case 0:return this.x;case 1:return this.y;case 2:return this.z;default:throw new Error("THREE.Vector3: index is out of range: "+t)}}clone(){return new this.constructor(this.x,this.y,this.z)}copy(t){return this.x=t.x,this.y=t.y,this.z=t.z,this}add(t){return this.x+=t.x,this.y+=t.y,this.z+=t.z,this}addScalar(t){return this.x+=t,this.y+=t,this.z+=t,this}addVectors(t,e){return this.x=t.x+e.x,this.y=t.y+e.y,this.z=t.z+e.z,this}addScaledVector(t,e){return this.x+=t.x*e,this.y+=t.y*e,this.z+=t.z*e,this}sub(t){return this.x-=t.x,this.y-=t.y,this.z-=t.z,this}subScalar(t){return this.x-=t,this.y-=t,this.z-=t,this}subVectors(t,e){return this.x=t.x-e.x,this.y=t.y-e.y,this.z=t.z-e.z,this}multiply(t){return this.x*=t.x,this.y*=t.y,this.z*=t.z,this}multiplyScalar(t){return this.x*=t,this.y*=t,this.z*=t,this}multiplyVectors(t,e){return this.x=t.x*e.x,this.y=t.y*e.y,this.z=t.z*e.z,this}applyEuler(t){return this.applyQuaternion(Vu.setFromEuler(t))}applyAxisAngle(t,e){return this.applyQuaternion(Vu.setFromAxisAngle(t,e))}applyMatrix3(t){let e=this.x,i=this.y,s=this.z,r=t.elements;return this.x=r[0]*e+r[3]*i+r[6]*s,this.y=r[1]*e+r[4]*i+r[7]*s,this.z=r[2]*e+r[5]*i+r[8]*s,this}applyNormalMatrix(t){return this.applyMatrix3(t).normalize()}applyMatrix4(t){let e=this.x,i=this.y,s=this.z,r=t.elements,o=1/(r[3]*e+r[7]*i+r[11]*s+r[15]);return this.x=(r[0]*e+r[4]*i+r[8]*s+r[12])*o,this.y=(r[1]*e+r[5]*i+r[9]*s+r[13])*o,this.z=(r[2]*e+r[6]*i+r[10]*s+r[14])*o,this}applyQuaternion(t){let e=this.x,i=this.y,s=this.z,r=t.x,o=t.y,a=t.z,l=t.w,c=2*(o*s-a*i),h=2*(a*e-r*s),u=2*(r*i-o*e);return this.x=e+l*c+o*u-a*h,this.y=i+l*h+a*c-r*u,this.z=s+l*u+r*h-o*c,this}project(t){return this.applyMatrix4(t.matrixWorldInverse).applyMatrix4(t.projectionMatrix)}unproject(t){return this.applyMatrix4(t.projectionMatrixInverse).applyMatrix4(t.matrixWorld)}transformDirection(t){let e=this.x,i=this.y,s=this.z,r=t.elements;return this.x=r[0]*e+r[4]*i+r[8]*s,this.y=r[1]*e+r[5]*i+r[9]*s,this.z=r[2]*e+r[6]*i+r[10]*s,this.normalize()}divide(t){return this.x/=t.x,this.y/=t.y,this.z/=t.z,this}divideScalar(t){return this.multiplyScalar(1/t)}min(t){return this.x=Math.min(this.x,t.x),this.y=Math.min(this.y,t.y),this.z=Math.min(this.z,t.z),this}max(t){return this.x=Math.max(this.x,t.x),this.y=Math.max(this.y,t.y),this.z=Math.max(this.z,t.z),this}clamp(t,e){return this.x=ne(this.x,t.x,e.x),this.y=ne(this.y,t.y,e.y),this.z=ne(this.z,t.z,e.z),this}clampScalar(t,e){return this.x=ne(this.x,t,e),this.y=ne(this.y,t,e),this.z=ne(this.z,t,e),this}clampLength(t,e){let i=this.length();return this.divideScalar(i||1).multiplyScalar(ne(i,t,e))}floor(){return this.x=Math.floor(this.x),this.y=Math.floor(this.y),this.z=Math.floor(this.z),this}ceil(){return this.x=Math.ceil(this.x),this.y=Math.ceil(this.y),this.z=Math.ceil(this.z),this}round(){return this.x=Math.round(this.x),this.y=Math.round(this.y),this.z=Math.round(this.z),this}roundToZero(){return this.x=Math.trunc(this.x),this.y=Math.trunc(this.y),this.z=Math.trunc(this.z),this}negate(){return this.x=-this.x,this.y=-this.y,this.z=-this.z,this}dot(t){return this.x*t.x+this.y*t.y+this.z*t.z}lengthSq(){return this.x*this.x+this.y*this.y+this.z*this.z}length(){return Math.sqrt(this.x*this.x+this.y*this.y+this.z*this.z)}manhattanLength(){return Math.abs(this.x)+Math.abs(this.y)+Math.abs(this.z)}normalize(){return this.divideScalar(this.length()||1)}setLength(t){return this.normalize().multiplyScalar(t)}lerp(t,e){return this.x+=(t.x-this.x)*e,this.y+=(t.y-this.y)*e,this.z+=(t.z-this.z)*e,this}lerpVectors(t,e,i){return this.x=t.x+(e.x-t.x)*i,this.y=t.y+(e.y-t.y)*i,this.z=t.z+(e.z-t.z)*i,this}cross(t){return this.crossVectors(this,t)}crossVectors(t,e){let i=t.x,s=t.y,r=t.z,o=e.x,a=e.y,l=e.z;return this.x=s*l-r*a,this.y=r*o-i*l,this.z=i*a-s*o,this}projectOnVector(t){let e=t.lengthSq();if(e===0)return this.set(0,0,0);let i=t.dot(this)/e;return this.copy(t).multiplyScalar(i)}projectOnPlane(t){return Ac.copy(this).projectOnVector(t),this.sub(Ac)}reflect(t){return this.sub(Ac.copy(t).multiplyScalar(2*this.dot(t)))}angleTo(t){let e=Math.sqrt(this.lengthSq()*t.lengthSq());if(e===0)return Math.PI/2;let i=this.dot(t)/e;return Math.acos(ne(i,-1,1))}distanceTo(t){return Math.sqrt(this.distanceToSquared(t))}distanceToSquared(t){let e=this.x-t.x,i=this.y-t.y,s=this.z-t.z;return e*e+i*i+s*s}manhattanDistanceTo(t){return Math.abs(this.x-t.x)+Math.abs(this.y-t.y)+Math.abs(this.z-t.z)}setFromSpherical(t){return this.setFromSphericalCoords(t.radius,t.phi,t.theta)}setFromSphericalCoords(t,e,i){let s=Math.sin(e)*t;return this.x=s*Math.sin(i),this.y=Math.cos(e)*t,this.z=s*Math.cos(i),this}setFromCylindrical(t){return this.setFromCylindricalCoords(t.radius,t.theta,t.y)}setFromCylindricalCoords(t,e,i){return this.x=t*Math.sin(e),this.y=i,this.z=t*Math.cos(e),this}setFromMatrixPosition(t){let e=t.elements;return this.x=e[12],this.y=e[13],this.z=e[14],this}setFromMatrixScale(t){let e=this.setFromMatrixColumn(t,0).length(),i=this.setFromMatrixColumn(t,1).length(),s=this.setFromMatrixColumn(t,2).length();return this.x=e,this.y=i,this.z=s,this}setFromMatrixColumn(t,e){return this.fromArray(t.elements,e*4)}setFromMatrix3Column(t,e){return this.fromArray(t.elements,e*3)}setFromEuler(t){return this.x=t._x,this.y=t._y,this.z=t._z,this}setFromColor(t){return this.x=t.r,this.y=t.g,this.z=t.b,this}equals(t){return t.x===this.x&&t.y===this.y&&t.z===this.z}fromArray(t,e=0){return this.x=t[e],this.y=t[e+1],this.z=t[e+2],this}toArray(t=[],e=0){return t[e]=this.x,t[e+1]=this.y,t[e+2]=this.z,t}fromBufferAttribute(t,e){return this.x=t.getX(e),this.y=t.getY(e),this.z=t.getZ(e),this}random(){return this.x=Math.random(),this.y=Math.random(),this.z=Math.random(),this}randomDirection(){let t=Math.random()*Math.PI*2,e=Math.random()*2-1,i=Math.sqrt(1-e*e);return this.x=i*Math.cos(t),this.y=e,this.z=i*Math.sin(t),this}*[Symbol.iterator](){yield this.x,yield this.y,yield this.z}},Ac=new D,Vu=new Mn,Qt=class n{static{n.prototype.isMatrix3=!0}constructor(t,e,i,s,r,o,a,l,c){this.elements=[1,0,0,0,1,0,0,0,1],t!==void 0&&this.set(t,e,i,s,r,o,a,l,c)}set(t,e,i,s,r,o,a,l,c){let h=this.elements;return h[0]=t,h[1]=s,h[2]=a,h[3]=e,h[4]=r,h[5]=l,h[6]=i,h[7]=o,h[8]=c,this}identity(){return this.set(1,0,0,0,1,0,0,0,1),this}copy(t){let e=this.elements,i=t.elements;return e[0]=i[0],e[1]=i[1],e[2]=i[2],e[3]=i[3],e[4]=i[4],e[5]=i[5],e[6]=i[6],e[7]=i[7],e[8]=i[8],this}extractBasis(t,e,i){return t.setFromMatrix3Column(this,0),e.setFromMatrix3Column(this,1),i.setFromMatrix3Column(this,2),this}setFromMatrix4(t){let e=t.elements;return this.set(e[0],e[4],e[8],e[1],e[5],e[9],e[2],e[6],e[10]),this}multiply(t){return this.multiplyMatrices(this,t)}premultiply(t){return this.multiplyMatrices(t,this)}multiplyMatrices(t,e){let i=t.elements,s=e.elements,r=this.elements,o=i[0],a=i[3],l=i[6],c=i[1],h=i[4],u=i[7],d=i[2],f=i[5],p=i[8],_=s[0],m=s[3],g=s[6],y=s[1],b=s[4],x=s[7],S=s[2],E=s[5],C=s[8];return r[0]=o*_+a*y+l*S,r[3]=o*m+a*b+l*E,r[6]=o*g+a*x+l*C,r[1]=c*_+h*y+u*S,r[4]=c*m+h*b+u*E,r[7]=c*g+h*x+u*C,r[2]=d*_+f*y+p*S,r[5]=d*m+f*b+p*E,r[8]=d*g+f*x+p*C,this}multiplyScalar(t){let e=this.elements;return e[0]*=t,e[3]*=t,e[6]*=t,e[1]*=t,e[4]*=t,e[7]*=t,e[2]*=t,e[5]*=t,e[8]*=t,this}determinant(){let t=this.elements,e=t[0],i=t[1],s=t[2],r=t[3],o=t[4],a=t[5],l=t[6],c=t[7],h=t[8];return e*o*h-e*a*c-i*r*h+i*a*l+s*r*c-s*o*l}invert(){let t=this.elements,e=t[0],i=t[1],s=t[2],r=t[3],o=t[4],a=t[5],l=t[6],c=t[7],h=t[8],u=h*o-a*c,d=a*l-h*r,f=c*r-o*l,p=e*u+i*d+s*f;if(p===0)return this.set(0,0,0,0,0,0,0,0,0);let _=1/p;return t[0]=u*_,t[1]=(s*c-h*i)*_,t[2]=(a*i-s*o)*_,t[3]=d*_,t[4]=(h*e-s*l)*_,t[5]=(s*r-a*e)*_,t[6]=f*_,t[7]=(i*l-c*e)*_,t[8]=(o*e-i*r)*_,this}transpose(){let t,e=this.elements;return t=e[1],e[1]=e[3],e[3]=t,t=e[2],e[2]=e[6],e[6]=t,t=e[5],e[5]=e[7],e[7]=t,this}getNormalMatrix(t){return this.setFromMatrix4(t).invert().transpose()}transposeIntoArray(t){let e=this.elements;return t[0]=e[0],t[1]=e[3],t[2]=e[6],t[3]=e[1],t[4]=e[4],t[5]=e[7],t[6]=e[2],t[7]=e[5],t[8]=e[8],this}setUvTransform(t,e,i,s,r,o,a){let l=Math.cos(r),c=Math.sin(r);return this.set(i*l,i*c,-i*(l*o+c*a)+o+t,-s*c,s*l,-s*(-c*o+l*a)+a+e,0,0,1),this}scale(t,e){return Ps("Matrix3: .scale() is deprecated. Use .makeScale() instead."),this.premultiply(Rc.makeScale(t,e)),this}rotate(t){return Ps("Matrix3: .rotate() is deprecated. Use .makeRotation() instead."),this.premultiply(Rc.makeRotation(-t)),this}translate(t,e){return Ps("Matrix3: .translate() is deprecated. Use .makeTranslation() instead."),this.premultiply(Rc.makeTranslation(t,e)),this}makeTranslation(t,e){return t.isVector2?this.set(1,0,t.x,0,1,t.y,0,0,1):this.set(1,0,t,0,1,e,0,0,1),this}makeRotation(t){let e=Math.cos(t),i=Math.sin(t);return this.set(e,-i,0,i,e,0,0,0,1),this}makeScale(t,e){return this.set(t,0,0,0,e,0,0,0,1),this}equals(t){let e=this.elements,i=t.elements;for(let s=0;s<9;s++)if(e[s]!==i[s])return!1;return!0}fromArray(t,e=0){for(let i=0;i<9;i++)this.elements[i]=t[i+e];return this}toArray(t=[],e=0){let i=this.elements;return t[e]=i[0],t[e+1]=i[1],t[e+2]=i[2],t[e+3]=i[3],t[e+4]=i[4],t[e+5]=i[5],t[e+6]=i[6],t[e+7]=i[7],t[e+8]=i[8],t}clone(){return new this.constructor().fromArray(this.elements)}},Rc=new Qt,Gu=new Qt().set(.4123908,.3575843,.1804808,.212639,.7151687,.0721923,.0193308,.1191948,.9505322),Wu=new Qt().set(3.2409699,-1.5373832,-.4986108,-.9692436,1.8759675,.0415551,.0556301,-.203977,1.0569715);function n0(){let n={enabled:!0,workingColorSpace:ro,spaces:{},convert:function(s,r,o){return this.enabled===!1||r===o||!r||!o||(this.spaces[r].transfer===we&&(s.r=Xi(s.r),s.g=Xi(s.g),s.b=Xi(s.b)),this.spaces[r].primaries!==this.spaces[o].primaries&&(s.applyMatrix3(this.spaces[r].toXYZ),s.applyMatrix3(this.spaces[o].fromXYZ)),this.spaces[o].transfer===we&&(s.r=dr(s.r),s.g=dr(s.g),s.b=dr(s.b))),s},workingToColorSpace:function(s,r){return this.convert(s,this.workingColorSpace,r)},colorSpaceToWorking:function(s,r){return this.convert(s,r,this.workingColorSpace)},getPrimaries:function(s){return this.spaces[s].primaries},getTransfer:function(s){return s===Yi?oo:this.spaces[s].transfer},getToneMappingMode:function(s){return this.spaces[s].outputColorSpaceConfig.toneMappingMode||"standard"},getLuminanceCoefficients:function(s,r=this.workingColorSpace){return s.fromArray(this.spaces[r].luminanceCoefficients)},define:function(s){Object.assign(this.spaces,s)},_getMatrix:function(s,r,o){return s.copy(this.spaces[r].toXYZ).multiply(this.spaces[o].fromXYZ)},_getDrawingBufferColorSpace:function(s){return this.spaces[s].outputColorSpaceConfig.drawingBufferColorSpace},_getUnpackColorSpace:function(s=this.workingColorSpace){return this.spaces[s].workingColorSpaceConfig.unpackColorSpace},fromWorkingColorSpace:function(s,r){return Ps("ColorManagement: .fromWorkingColorSpace() has been renamed to .workingToColorSpace()."),n.workingToColorSpace(s,r)},toWorkingColorSpace:function(s,r){return Ps("ColorManagement: .toWorkingColorSpace() has been renamed to .colorSpaceToWorking()."),n.colorSpaceToWorking(s,r)}},t=[.64,.33,.3,.6,.15,.06],e=[.2126,.7152,.0722],i=[.3127,.329];return n.define({[ro]:{primaries:t,whitePoint:i,transfer:oo,toXYZ:Gu,fromXYZ:Wu,luminanceCoefficients:e,workingColorSpaceConfig:{unpackColorSpace:Te},outputColorSpaceConfig:{drawingBufferColorSpace:Te}},[Te]:{primaries:t,whitePoint:i,transfer:we,toXYZ:Gu,fromXYZ:Wu,luminanceCoefficients:e,outputColorSpaceConfig:{drawingBufferColorSpace:Te}}}),n}var de=n0();function Xi(n){return n<.04045?n*.0773993808:Math.pow(n*.9478672986+.0521327014,2.4)}function dr(n){return n<.0031308?n*12.92:1.055*Math.pow(n,.41666)-.055}var $s,Ha=class{static getDataURL(t,e="image/png"){if(/^data:/i.test(t.src)||typeof HTMLCanvasElement>"u")return t.src;let i;if(t instanceof HTMLCanvasElement)i=t;else{$s===void 0&&($s=mr("canvas")),$s.width=t.width,$s.height=t.height;let s=$s.getContext("2d");t instanceof ImageData?s.putImageData(t,0,0):s.drawImage(t,0,0,t.width,t.height),i=$s}return i.toDataURL(e)}static sRGBToLinear(t){if(typeof HTMLImageElement<"u"&&t instanceof HTMLImageElement||typeof HTMLCanvasElement<"u"&&t instanceof HTMLCanvasElement||typeof ImageBitmap<"u"&&t instanceof ImageBitmap){let e=mr("canvas");e.width=t.width,e.height=t.height;let i=e.getContext("2d");i.drawImage(t,0,0,t.width,t.height);let s=i.getImageData(0,0,t.width,t.height),r=s.data;for(let o=0;o<r.length;o++)r[o]=Xi(r[o]/255)*255;return i.putImageData(s,0,0),e}else if(t.data){let e=t.data.slice(0);for(let i=0;i<e.length;i++)e instanceof Uint8Array||e instanceof Uint8ClampedArray?e[i]=Math.floor(Xi(e[i]/255)*255):e[i]=Xi(e[i]);return{data:e,width:t.width,height:t.height}}else return Yt("ImageUtils.sRGBToLinear(): Unsupported image type. No color space conversion applied."),t}},i0=0,xr=class{constructor(t=null){this.isTextureSource=!0,Object.defineProperty(this,"id",{value:i0++}),this.uuid=zs(),this.data=t,this.dataReady=!0,this.version=0}getSize(t){let e=this.data;return typeof HTMLVideoElement<"u"&&e instanceof HTMLVideoElement?t.set(e.videoWidth,e.videoHeight,0):typeof VideoFrame<"u"&&e instanceof VideoFrame?t.set(e.displayWidth,e.displayHeight,0):e!==null?t.set(e.width,e.height,e.depth||0):t.set(0,0,0),t}set needsUpdate(t){t===!0&&this.version++}toJSON(t){let e=t===void 0||typeof t=="string";if(!e&&t.images[this.uuid]!==void 0)return t.images[this.uuid];let i={uuid:this.uuid,url:""},s=this.data;if(s!==null){let r;if(Array.isArray(s)){r=[];for(let o=0,a=s.length;o<a;o++)s[o].isDataTexture?r.push(Cc(s[o].image)):r.push(Cc(s[o]))}else r=Cc(s);i.url=r}return e||(t.images[this.uuid]=i),i}};function Cc(n){return typeof HTMLImageElement<"u"&&n instanceof HTMLImageElement||typeof HTMLCanvasElement<"u"&&n instanceof HTMLCanvasElement||typeof ImageBitmap<"u"&&n instanceof ImageBitmap?Ha.getDataURL(n):n.data?{data:Array.from(n.data),width:n.width,height:n.height,type:n.data.constructor.name}:(Yt("Texture: Unable to serialize Texture."),{})}var s0=0,Pc=new D,Sn=class n extends hi{constructor(t=n.DEFAULT_IMAGE,e=n.DEFAULT_MAPPING,i=yi,s=yi,r=tn,o=Pi,a=ei,l=zn,c=n.DEFAULT_ANISOTROPY,h=Yi){super(),this.isTexture=!0,Object.defineProperty(this,"id",{value:s0++}),this.uuid=zs(),this.name="",this.source=new xr(t),this.mipmaps=[],this.mapping=e,this.channel=0,this.wrapS=i,this.wrapT=s,this.magFilter=r,this.minFilter=o,this.anisotropy=c,this.format=a,this.internalFormat=null,this.type=l,this.offset=new at(0,0),this.repeat=new at(1,1),this.center=new at(0,0),this.rotation=0,this.matrixAutoUpdate=!0,this.matrix=new Qt,this.generateMipmaps=!0,this.premultiplyAlpha=!1,this.flipY=!0,this.unpackAlignment=4,this.colorSpace=h,this.userData={},this.updateRanges=[],this.version=0,this.onUpdate=null,this.renderTarget=null,this.isRenderTargetTexture=!1,this.isArrayTexture=!!(t&&t.depth&&t.depth>1),this.pmremVersion=0,this.normalized=!1}get width(){return this.source.getSize(Pc).x}get height(){return this.source.getSize(Pc).y}get depth(){return this.source.getSize(Pc).z}get image(){return this.source.data}set image(t){this.source.data=t}updateMatrix(){this.matrix.setUvTransform(this.offset.x,this.offset.y,this.repeat.x,this.repeat.y,this.rotation,this.center.x,this.center.y)}addUpdateRange(t,e){this.updateRanges.push({start:t,count:e})}clearUpdateRanges(){this.updateRanges.length=0}clone(){return new this.constructor().copy(this)}copy(t){return this.name=t.name,this.source=t.source,this.mipmaps=t.mipmaps.slice(0),this.mapping=t.mapping,this.channel=t.channel,this.wrapS=t.wrapS,this.wrapT=t.wrapT,this.magFilter=t.magFilter,this.minFilter=t.minFilter,this.anisotropy=t.anisotropy,this.format=t.format,this.internalFormat=t.internalFormat,this.type=t.type,this.normalized=t.normalized,this.offset.copy(t.offset),this.repeat.copy(t.repeat),this.center.copy(t.center),this.rotation=t.rotation,this.matrixAutoUpdate=t.matrixAutoUpdate,this.matrix.copy(t.matrix),this.generateMipmaps=t.generateMipmaps,this.premultiplyAlpha=t.premultiplyAlpha,this.flipY=t.flipY,this.unpackAlignment=t.unpackAlignment,this.colorSpace=t.colorSpace,this.renderTarget=t.renderTarget,this.isRenderTargetTexture=t.isRenderTargetTexture,this.isArrayTexture=t.isArrayTexture,this.userData=JSON.parse(JSON.stringify(t.userData)),this.needsUpdate=!0,this}setValues(t){for(let e in t){let i=t[e];if(i===void 0){Yt(`Texture.setValues(): parameter '${e}' has value of undefined.`);continue}let s=this[e];if(s===void 0){Yt(`Texture.setValues(): property '${e}' does not exist.`);continue}s&&i&&s.isVector2&&i.isVector2||s&&i&&s.isVector3&&i.isVector3||s&&i&&s.isMatrix3&&i.isMatrix3?s.copy(i):this[e]=i}}toJSON(t){let e=t===void 0||typeof t=="string";if(!e&&t.textures[this.uuid]!==void 0)return t.textures[this.uuid];let i={metadata:{version:4.7,type:"Texture",generator:"Texture.toJSON"},uuid:this.uuid,name:this.name,image:this.source.toJSON(t).uuid,mapping:this.mapping,channel:this.channel,repeat:[this.repeat.x,this.repeat.y],offset:[this.offset.x,this.offset.y],center:[this.center.x,this.center.y],rotation:this.rotation,wrap:[this.wrapS,this.wrapT],format:this.format,internalFormat:this.internalFormat,type:this.type,normalized:this.normalized,colorSpace:this.colorSpace,minFilter:this.minFilter,magFilter:this.magFilter,anisotropy:this.anisotropy,flipY:this.flipY,generateMipmaps:this.generateMipmaps,premultiplyAlpha:this.premultiplyAlpha,unpackAlignment:this.unpackAlignment};return Object.keys(this.userData).length>0&&(i.userData=this.userData),e||(t.textures[this.uuid]=i),i}dispose(){this.dispatchEvent({type:"dispose"})}transformUv(t){if(this.mapping!==bh)return t;if(t.applyMatrix3(this.matrix),t.x<0||t.x>1)switch(this.wrapS){case Ba:t.x=t.x-Math.floor(t.x);break;case yi:t.x=t.x<0?0:1;break;case za:Math.abs(Math.floor(t.x)%2)===1?t.x=Math.ceil(t.x)-t.x:t.x=t.x-Math.floor(t.x);break}if(t.y<0||t.y>1)switch(this.wrapT){case Ba:t.y=t.y-Math.floor(t.y);break;case yi:t.y=t.y<0?0:1;break;case za:Math.abs(Math.floor(t.y)%2)===1?t.y=Math.ceil(t.y)-t.y:t.y=t.y-Math.floor(t.y);break}return this.flipY&&(t.y=1-t.y),t}set needsUpdate(t){t===!0&&(this.version++,this.source.needsUpdate=!0)}set needsPMREMUpdate(t){t===!0&&this.pmremVersion++}};Sn.DEFAULT_IMAGE=null;Sn.DEFAULT_MAPPING=bh;Sn.DEFAULT_ANISOTROPY=1;var Be=class n{static{n.prototype.isVector4=!0}constructor(t=0,e=0,i=0,s=1){this.x=t,this.y=e,this.z=i,this.w=s}get width(){return this.z}set width(t){this.z=t}get height(){return this.w}set height(t){this.w=t}set(t,e,i,s){return this.x=t,this.y=e,this.z=i,this.w=s,this}setScalar(t){return this.x=t,this.y=t,this.z=t,this.w=t,this}setX(t){return this.x=t,this}setY(t){return this.y=t,this}setZ(t){return this.z=t,this}setW(t){return this.w=t,this}setComponent(t,e){switch(t){case 0:this.x=e;break;case 1:this.y=e;break;case 2:this.z=e;break;case 3:this.w=e;break;default:throw new Error("THREE.Vector4: index is out of range: "+t)}return this}getComponent(t){switch(t){case 0:return this.x;case 1:return this.y;case 2:return this.z;case 3:return this.w;default:throw new Error("THREE.Vector4: index is out of range: "+t)}}clone(){return new this.constructor(this.x,this.y,this.z,this.w)}copy(t){return this.x=t.x,this.y=t.y,this.z=t.z,this.w=t.w!==void 0?t.w:1,this}add(t){return this.x+=t.x,this.y+=t.y,this.z+=t.z,this.w+=t.w,this}addScalar(t){return this.x+=t,this.y+=t,this.z+=t,this.w+=t,this}addVectors(t,e){return this.x=t.x+e.x,this.y=t.y+e.y,this.z=t.z+e.z,this.w=t.w+e.w,this}addScaledVector(t,e){return this.x+=t.x*e,this.y+=t.y*e,this.z+=t.z*e,this.w+=t.w*e,this}sub(t){return this.x-=t.x,this.y-=t.y,this.z-=t.z,this.w-=t.w,this}subScalar(t){return this.x-=t,this.y-=t,this.z-=t,this.w-=t,this}subVectors(t,e){return this.x=t.x-e.x,this.y=t.y-e.y,this.z=t.z-e.z,this.w=t.w-e.w,this}multiply(t){return this.x*=t.x,this.y*=t.y,this.z*=t.z,this.w*=t.w,this}multiplyScalar(t){return this.x*=t,this.y*=t,this.z*=t,this.w*=t,this}applyMatrix4(t){let e=this.x,i=this.y,s=this.z,r=this.w,o=t.elements;return this.x=o[0]*e+o[4]*i+o[8]*s+o[12]*r,this.y=o[1]*e+o[5]*i+o[9]*s+o[13]*r,this.z=o[2]*e+o[6]*i+o[10]*s+o[14]*r,this.w=o[3]*e+o[7]*i+o[11]*s+o[15]*r,this}divide(t){return this.x/=t.x,this.y/=t.y,this.z/=t.z,this.w/=t.w,this}divideScalar(t){return this.multiplyScalar(1/t)}setAxisAngleFromQuaternion(t){this.w=2*Math.acos(t.w);let e=Math.sqrt(1-t.w*t.w);return e<1e-4?(this.x=1,this.y=0,this.z=0):(this.x=t.x/e,this.y=t.y/e,this.z=t.z/e),this}setAxisAngleFromRotationMatrix(t){let e,i,s,r,l=t.elements,c=l[0],h=l[4],u=l[8],d=l[1],f=l[5],p=l[9],_=l[2],m=l[6],g=l[10];if(Math.abs(h-d)<.01&&Math.abs(u-_)<.01&&Math.abs(p-m)<.01){if(Math.abs(h+d)<.1&&Math.abs(u+_)<.1&&Math.abs(p+m)<.1&&Math.abs(c+f+g-3)<.1)return this.set(1,0,0,0),this;e=Math.PI;let b=(c+1)/2,x=(f+1)/2,S=(g+1)/2,E=(h+d)/4,C=(u+_)/4,v=(p+m)/4;return b>x&&b>S?b<.01?(i=0,s=.707106781,r=.707106781):(i=Math.sqrt(b),s=E/i,r=C/i):x>S?x<.01?(i=.707106781,s=0,r=.707106781):(s=Math.sqrt(x),i=E/s,r=v/s):S<.01?(i=.707106781,s=.707106781,r=0):(r=Math.sqrt(S),i=C/r,s=v/r),this.set(i,s,r,e),this}let y=Math.sqrt((m-p)*(m-p)+(u-_)*(u-_)+(d-h)*(d-h));return Math.abs(y)<.001&&(y=1),this.x=(m-p)/y,this.y=(u-_)/y,this.z=(d-h)/y,this.w=Math.acos((c+f+g-1)/2),this}setFromMatrixPosition(t){let e=t.elements;return this.x=e[12],this.y=e[13],this.z=e[14],this.w=e[15],this}min(t){return this.x=Math.min(this.x,t.x),this.y=Math.min(this.y,t.y),this.z=Math.min(this.z,t.z),this.w=Math.min(this.w,t.w),this}max(t){return this.x=Math.max(this.x,t.x),this.y=Math.max(this.y,t.y),this.z=Math.max(this.z,t.z),this.w=Math.max(this.w,t.w),this}clamp(t,e){return this.x=ne(this.x,t.x,e.x),this.y=ne(this.y,t.y,e.y),this.z=ne(this.z,t.z,e.z),this.w=ne(this.w,t.w,e.w),this}clampScalar(t,e){return this.x=ne(this.x,t,e),this.y=ne(this.y,t,e),this.z=ne(this.z,t,e),this.w=ne(this.w,t,e),this}clampLength(t,e){let i=this.length();return this.divideScalar(i||1).multiplyScalar(ne(i,t,e))}floor(){return this.x=Math.floor(this.x),this.y=Math.floor(this.y),this.z=Math.floor(this.z),this.w=Math.floor(this.w),this}ceil(){return this.x=Math.ceil(this.x),this.y=Math.ceil(this.y),this.z=Math.ceil(this.z),this.w=Math.ceil(this.w),this}round(){return this.x=Math.round(this.x),this.y=Math.round(this.y),this.z=Math.round(this.z),this.w=Math.round(this.w),this}roundToZero(){return this.x=Math.trunc(this.x),this.y=Math.trunc(this.y),this.z=Math.trunc(this.z),this.w=Math.trunc(this.w),this}negate(){return this.x=-this.x,this.y=-this.y,this.z=-this.z,this.w=-this.w,this}dot(t){return this.x*t.x+this.y*t.y+this.z*t.z+this.w*t.w}lengthSq(){return this.x*this.x+this.y*this.y+this.z*this.z+this.w*this.w}length(){return Math.sqrt(this.x*this.x+this.y*this.y+this.z*this.z+this.w*this.w)}manhattanLength(){return Math.abs(this.x)+Math.abs(this.y)+Math.abs(this.z)+Math.abs(this.w)}normalize(){return this.divideScalar(this.length()||1)}setLength(t){return this.normalize().multiplyScalar(t)}lerp(t,e){return this.x+=(t.x-this.x)*e,this.y+=(t.y-this.y)*e,this.z+=(t.z-this.z)*e,this.w+=(t.w-this.w)*e,this}lerpVectors(t,e,i){return this.x=t.x+(e.x-t.x)*i,this.y=t.y+(e.y-t.y)*i,this.z=t.z+(e.z-t.z)*i,this.w=t.w+(e.w-t.w)*i,this}equals(t){return t.x===this.x&&t.y===this.y&&t.z===this.z&&t.w===this.w}fromArray(t,e=0){return this.x=t[e],this.y=t[e+1],this.z=t[e+2],this.w=t[e+3],this}toArray(t=[],e=0){return t[e]=this.x,t[e+1]=this.y,t[e+2]=this.z,t[e+3]=this.w,t}fromBufferAttribute(t,e){return this.x=t.getX(e),this.y=t.getY(e),this.z=t.getZ(e),this.w=t.getW(e),this}random(){return this.x=Math.random(),this.y=Math.random(),this.z=Math.random(),this.w=Math.random(),this}*[Symbol.iterator](){yield this.x,yield this.y,yield this.z,yield this.w}},Va=class extends hi{constructor(t=1,e=1,i={}){super(),i=Object.assign({generateMipmaps:!1,internalFormat:null,minFilter:tn,depthBuffer:!0,stencilBuffer:!1,resolveColorBuffer:!0,resolveDepthBuffer:!0,resolveStencilBuffer:!0,storeMultisampledColorBuffer:!0,storeMultisampledDepthBuffer:!0,storeMultisampledStencilBuffer:!0,depthTexture:null,samples:0,count:1,depth:1,multiview:!1,useArrayDepthTexture:!1},i),this.isRenderTarget=!0,this.width=t,this.height=e,this.depth=i.depth,this.scissor=new Be(0,0,t,e),this.scissorTest=!1,this.viewport=new Be(0,0,t,e),this.textures=[];let s={width:t,height:e,depth:i.depth},r=new Sn(s),o=i.count;for(let a=0;a<o;a++)this.textures[a]=r.clone(),this.textures[a].isRenderTargetTexture=!0,this.textures[a].renderTarget=this;this._setTextureOptions(i),this.depthBuffer=i.depthBuffer,this.stencilBuffer=i.stencilBuffer,this.resolveColorBuffer=i.resolveColorBuffer,this.resolveDepthBuffer=i.resolveDepthBuffer,this.resolveStencilBuffer=i.resolveStencilBuffer,this.storeMultisampledColorBuffer=i.storeMultisampledColorBuffer,this.storeMultisampledDepthBuffer=i.storeMultisampledDepthBuffer,this.storeMultisampledStencilBuffer=i.storeMultisampledStencilBuffer,this._depthTexture=null,this.depthTexture=i.depthTexture,this.samples=i.samples,this.multiview=i.multiview,this.useArrayDepthTexture=i.useArrayDepthTexture}_setTextureOptions(t={}){let e={minFilter:tn,generateMipmaps:!1,flipY:!1,internalFormat:null};t.mapping!==void 0&&(e.mapping=t.mapping),t.wrapS!==void 0&&(e.wrapS=t.wrapS),t.wrapT!==void 0&&(e.wrapT=t.wrapT),t.wrapR!==void 0&&(e.wrapR=t.wrapR),t.magFilter!==void 0&&(e.magFilter=t.magFilter),t.minFilter!==void 0&&(e.minFilter=t.minFilter),t.format!==void 0&&(e.format=t.format),t.type!==void 0&&(e.type=t.type),t.anisotropy!==void 0&&(e.anisotropy=t.anisotropy),t.colorSpace!==void 0&&(e.colorSpace=t.colorSpace),t.flipY!==void 0&&(e.flipY=t.flipY),t.generateMipmaps!==void 0&&(e.generateMipmaps=t.generateMipmaps),t.internalFormat!==void 0&&(e.internalFormat=t.internalFormat);for(let i=0;i<this.textures.length;i++)this.textures[i].setValues(e)}get texture(){return this.textures[0]}set texture(t){this.textures[0]=t}set depthTexture(t){this._depthTexture!==null&&this._depthTexture.renderTarget===this&&(this._depthTexture.renderTarget=null),t!==null&&t.renderTarget===null&&(t.renderTarget=this),this._depthTexture=t}get depthTexture(){return this._depthTexture}setSize(t,e,i=1){if(this.width!==t||this.height!==e||this.depth!==i){this.width=t,this.height=e,this.depth=i;for(let s=0,r=this.textures.length;s<r;s++)this.textures[s].image.width=t,this.textures[s].image.height=e,this.textures[s].image.depth=i,this.textures[s].isData3DTexture!==!0&&(this.textures[s].isArrayTexture=this.textures[s].image.depth>1);this.dispose()}this.viewport.set(0,0,t,e),this.scissor.set(0,0,t,e)}clone(){return new this.constructor().copy(this)}copy(t){this.width=t.width,this.height=t.height,this.depth=t.depth,this.scissor.copy(t.scissor),this.scissorTest=t.scissorTest,this.viewport.copy(t.viewport),this.textures.length=0;for(let e=0,i=t.textures.length;e<i;e++){this.textures[e]=t.textures[e].clone(),this.textures[e].isRenderTargetTexture=!0,this.textures[e].renderTarget=this;let s=Object.assign({},t.textures[e].image);this.textures[e].source=new xr(s)}if(this.depthBuffer=t.depthBuffer,this.stencilBuffer=t.stencilBuffer,this.resolveColorBuffer=t.resolveColorBuffer,this.resolveDepthBuffer=t.resolveDepthBuffer,this.resolveStencilBuffer=t.resolveStencilBuffer,this.storeMultisampledColorBuffer=t.storeMultisampledColorBuffer,this.storeMultisampledDepthBuffer=t.storeMultisampledDepthBuffer,this.storeMultisampledStencilBuffer=t.storeMultisampledStencilBuffer,t.depthTexture!==null)if(t.depthTexture.renderTarget===t){let e=t.depthTexture.clone();e.renderTarget=null,this.depthTexture=e}else this.depthTexture=t.depthTexture;return this.samples=t.samples,this.multiview=t.multiview,this.useArrayDepthTexture=t.useArrayDepthTexture,this}dispose(){this.dispatchEvent({type:"dispose"})}},ln=class extends Va{constructor(t=1,e=1,i={}){super(t,e,i),this.isWebGLRenderTarget=!0}},ao=class extends Sn{constructor(t=null,e=1,i=1,s=1){super(null),this.isDataArrayTexture=!0,this.image={data:t,width:e,height:i,depth:s},this.magFilter=Ke,this.minFilter=Ke,this.wrapR=yi,this.generateMipmaps=!1,this.flipY=!1,this.unpackAlignment=1,this.layerUpdates=new Set}copy(t){return super.copy(t),this.wrapR=t.wrapR,this}addLayerUpdate(t){this.layerUpdates.add(t)}clearLayerUpdates(){this.layerUpdates.clear()}};var Ga=class extends Sn{constructor(t=null,e=1,i=1,s=1){super(null),this.isData3DTexture=!0,this.image={data:t,width:e,height:i,depth:s},this.magFilter=Ke,this.minFilter=Ke,this.wrapR=yi,this.generateMipmaps=!1,this.flipY=!1,this.unpackAlignment=1}copy(t){return super.copy(t),this.wrapR=t.wrapR,this}};var pe=class n{static{n.prototype.isMatrix4=!0}constructor(t,e,i,s,r,o,a,l,c,h,u,d,f,p,_,m){this.elements=[1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1],t!==void 0&&this.set(t,e,i,s,r,o,a,l,c,h,u,d,f,p,_,m)}set(t,e,i,s,r,o,a,l,c,h,u,d,f,p,_,m){let g=this.elements;return g[0]=t,g[4]=e,g[8]=i,g[12]=s,g[1]=r,g[5]=o,g[9]=a,g[13]=l,g[2]=c,g[6]=h,g[10]=u,g[14]=d,g[3]=f,g[7]=p,g[11]=_,g[15]=m,this}identity(){return this.set(1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1),this}clone(){return new n().fromArray(this.elements)}copy(t){let e=this.elements,i=t.elements;return e[0]=i[0],e[1]=i[1],e[2]=i[2],e[3]=i[3],e[4]=i[4],e[5]=i[5],e[6]=i[6],e[7]=i[7],e[8]=i[8],e[9]=i[9],e[10]=i[10],e[11]=i[11],e[12]=i[12],e[13]=i[13],e[14]=i[14],e[15]=i[15],this}copyPosition(t){let e=this.elements,i=t.elements;return e[12]=i[12],e[13]=i[13],e[14]=i[14],this}setFromMatrix3(t){let e=t.elements;return this.set(e[0],e[3],e[6],0,e[1],e[4],e[7],0,e[2],e[5],e[8],0,0,0,0,1),this}extractBasis(t,e,i){return this.determinantAffine()===0?(t.set(1,0,0),e.set(0,1,0),i.set(0,0,1),this):(t.setFromMatrixColumn(this,0),e.setFromMatrixColumn(this,1),i.setFromMatrixColumn(this,2),this)}makeBasis(t,e,i){return this.set(t.x,e.x,i.x,0,t.y,e.y,i.y,0,t.z,e.z,i.z,0,0,0,0,1),this}extractRotation(t){if(t.determinantAffine()===0)return this.identity();let e=this.elements,i=t.elements,s=1/Ks.setFromMatrixColumn(t,0).length(),r=1/Ks.setFromMatrixColumn(t,1).length(),o=1/Ks.setFromMatrixColumn(t,2).length();return e[0]=i[0]*s,e[1]=i[1]*s,e[2]=i[2]*s,e[3]=0,e[4]=i[4]*r,e[5]=i[5]*r,e[6]=i[6]*r,e[7]=0,e[8]=i[8]*o,e[9]=i[9]*o,e[10]=i[10]*o,e[11]=0,e[12]=0,e[13]=0,e[14]=0,e[15]=1,this}makeRotationFromEuler(t){let e=this.elements,i=t.x,s=t.y,r=t.z,o=Math.cos(i),a=Math.sin(i),l=Math.cos(s),c=Math.sin(s),h=Math.cos(r),u=Math.sin(r);if(t.order==="XYZ"){let d=o*h,f=o*u,p=a*h,_=a*u;e[0]=l*h,e[4]=-l*u,e[8]=c,e[1]=f+p*c,e[5]=d-_*c,e[9]=-a*l,e[2]=_-d*c,e[6]=p+f*c,e[10]=o*l}else if(t.order==="YXZ"){let d=l*h,f=l*u,p=c*h,_=c*u;e[0]=d+_*a,e[4]=p*a-f,e[8]=o*c,e[1]=o*u,e[5]=o*h,e[9]=-a,e[2]=f*a-p,e[6]=_+d*a,e[10]=o*l}else if(t.order==="ZXY"){let d=l*h,f=l*u,p=c*h,_=c*u;e[0]=d-_*a,e[4]=-o*u,e[8]=p+f*a,e[1]=f+p*a,e[5]=o*h,e[9]=_-d*a,e[2]=-o*c,e[6]=a,e[10]=o*l}else if(t.order==="ZYX"){let d=o*h,f=o*u,p=a*h,_=a*u;e[0]=l*h,e[4]=p*c-f,e[8]=d*c+_,e[1]=l*u,e[5]=_*c+d,e[9]=f*c-p,e[2]=-c,e[6]=a*l,e[10]=o*l}else if(t.order==="YZX"){let d=o*l,f=o*c,p=a*l,_=a*c;e[0]=l*h,e[4]=_-d*u,e[8]=p*u+f,e[1]=u,e[5]=o*h,e[9]=-a*h,e[2]=-c*h,e[6]=f*u+p,e[10]=d-_*u}else if(t.order==="XZY"){let d=o*l,f=o*c,p=a*l,_=a*c;e[0]=l*h,e[4]=-u,e[8]=c*h,e[1]=d*u+_,e[5]=o*h,e[9]=f*u-p,e[2]=p*u-f,e[6]=a*h,e[10]=_*u+d}return e[3]=0,e[7]=0,e[11]=0,e[12]=0,e[13]=0,e[14]=0,e[15]=1,this}makeRotationFromQuaternion(t){return this.compose(r0,t,o0)}lookAt(t,e,i){let s=this.elements;return Vn.subVectors(t,e),Vn.lengthSq()===0&&(Vn.z=1),Vn.normalize(),ji.crossVectors(i,Vn),ji.lengthSq()===0&&(Math.abs(i.z)===1?Vn.x+=1e-4:Vn.z+=1e-4,Vn.normalize(),ji.crossVectors(i,Vn)),ji.normalize(),sa.crossVectors(Vn,ji),s[0]=ji.x,s[4]=sa.x,s[8]=Vn.x,s[1]=ji.y,s[5]=sa.y,s[9]=Vn.y,s[2]=ji.z,s[6]=sa.z,s[10]=Vn.z,this}multiply(t){return this.multiplyMatrices(this,t)}premultiply(t){return this.multiplyMatrices(t,this)}multiplyMatrices(t,e){let i=t.elements,s=e.elements,r=this.elements,o=i[0],a=i[4],l=i[8],c=i[12],h=i[1],u=i[5],d=i[9],f=i[13],p=i[2],_=i[6],m=i[10],g=i[14],y=i[3],b=i[7],x=i[11],S=i[15],E=s[0],C=s[4],v=s[8],w=s[12],A=s[1],L=s[5],U=s[9],P=s[13],I=s[2],z=s[6],H=s[10],X=s[14],rt=s[3],J=s[7],tt=s[11],et=s[15];return r[0]=o*E+a*A+l*I+c*rt,r[4]=o*C+a*L+l*z+c*J,r[8]=o*v+a*U+l*H+c*tt,r[12]=o*w+a*P+l*X+c*et,r[1]=h*E+u*A+d*I+f*rt,r[5]=h*C+u*L+d*z+f*J,r[9]=h*v+u*U+d*H+f*tt,r[13]=h*w+u*P+d*X+f*et,r[2]=p*E+_*A+m*I+g*rt,r[6]=p*C+_*L+m*z+g*J,r[10]=p*v+_*U+m*H+g*tt,r[14]=p*w+_*P+m*X+g*et,r[3]=y*E+b*A+x*I+S*rt,r[7]=y*C+b*L+x*z+S*J,r[11]=y*v+b*U+x*H+S*tt,r[15]=y*w+b*P+x*X+S*et,this}multiplyScalar(t){let e=this.elements;return e[0]*=t,e[4]*=t,e[8]*=t,e[12]*=t,e[1]*=t,e[5]*=t,e[9]*=t,e[13]*=t,e[2]*=t,e[6]*=t,e[10]*=t,e[14]*=t,e[3]*=t,e[7]*=t,e[11]*=t,e[15]*=t,this}determinant(){let t=this.elements,e=t[0],i=t[4],s=t[8],r=t[12],o=t[1],a=t[5],l=t[9],c=t[13],h=t[2],u=t[6],d=t[10],f=t[14],p=t[3],_=t[7],m=t[11],g=t[15],y=l*f-c*d,b=a*f-c*u,x=a*d-l*u,S=o*f-c*h,E=o*d-l*h,C=o*u-a*h;return e*(_*y-m*b+g*x)-i*(p*y-m*S+g*E)+s*(p*b-_*S+g*C)-r*(p*x-_*E+m*C)}determinantAffine(){let t=this.elements,e=t[0],i=t[4],s=t[8],r=t[1],o=t[5],a=t[9],l=t[2],c=t[6],h=t[10];return e*(o*h-a*c)-i*(r*h-a*l)+s*(r*c-o*l)}transpose(){let t=this.elements,e;return e=t[1],t[1]=t[4],t[4]=e,e=t[2],t[2]=t[8],t[8]=e,e=t[6],t[6]=t[9],t[9]=e,e=t[3],t[3]=t[12],t[12]=e,e=t[7],t[7]=t[13],t[13]=e,e=t[11],t[11]=t[14],t[14]=e,this}setPosition(t,e,i){let s=this.elements;return t.isVector3?(s[12]=t.x,s[13]=t.y,s[14]=t.z):(s[12]=t,s[13]=e,s[14]=i),this}invert(){let t=this.elements,e=t[0],i=t[1],s=t[2],r=t[3],o=t[4],a=t[5],l=t[6],c=t[7],h=t[8],u=t[9],d=t[10],f=t[11],p=t[12],_=t[13],m=t[14],g=t[15],y=e*a-i*o,b=e*l-s*o,x=e*c-r*o,S=i*l-s*a,E=i*c-r*a,C=s*c-r*l,v=h*_-u*p,w=h*m-d*p,A=h*g-f*p,L=u*m-d*_,U=u*g-f*_,P=d*g-f*m,I=y*P-b*U+x*L+S*A-E*w+C*v;if(I===0)return this.set(0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0);let z=1/I;return t[0]=(a*P-l*U+c*L)*z,t[1]=(s*U-i*P-r*L)*z,t[2]=(_*C-m*E+g*S)*z,t[3]=(d*E-u*C-f*S)*z,t[4]=(l*A-o*P-c*w)*z,t[5]=(e*P-s*A+r*w)*z,t[6]=(m*x-p*C-g*b)*z,t[7]=(h*C-d*x+f*b)*z,t[8]=(o*U-a*A+c*v)*z,t[9]=(i*A-e*U-r*v)*z,t[10]=(p*E-_*x+g*y)*z,t[11]=(u*x-h*E-f*y)*z,t[12]=(a*w-o*L-l*v)*z,t[13]=(e*L-i*w+s*v)*z,t[14]=(_*b-p*S-m*y)*z,t[15]=(h*S-u*b+d*y)*z,this}scale(t){let e=this.elements,i=t.x,s=t.y,r=t.z;return e[0]*=i,e[4]*=s,e[8]*=r,e[1]*=i,e[5]*=s,e[9]*=r,e[2]*=i,e[6]*=s,e[10]*=r,e[3]*=i,e[7]*=s,e[11]*=r,this}getMaxScaleOnAxis(){let t=this.elements,e=t[0]*t[0]+t[1]*t[1]+t[2]*t[2],i=t[4]*t[4]+t[5]*t[5]+t[6]*t[6],s=t[8]*t[8]+t[9]*t[9]+t[10]*t[10];return Math.sqrt(Math.max(e,i,s))}makeTranslation(t,e,i){return t.isVector3?this.set(1,0,0,t.x,0,1,0,t.y,0,0,1,t.z,0,0,0,1):this.set(1,0,0,t,0,1,0,e,0,0,1,i,0,0,0,1),this}makeRotationX(t){let e=Math.cos(t),i=Math.sin(t);return this.set(1,0,0,0,0,e,-i,0,0,i,e,0,0,0,0,1),this}makeRotationY(t){let e=Math.cos(t),i=Math.sin(t);return this.set(e,0,i,0,0,1,0,0,-i,0,e,0,0,0,0,1),this}makeRotationZ(t){let e=Math.cos(t),i=Math.sin(t);return this.set(e,-i,0,0,i,e,0,0,0,0,1,0,0,0,0,1),this}makeRotationAxis(t,e){let i=Math.cos(e),s=Math.sin(e),r=1-i,o=t.x,a=t.y,l=t.z,c=r*o,h=r*a;return this.set(c*o+i,c*a-s*l,c*l+s*a,0,c*a+s*l,h*a+i,h*l-s*o,0,c*l-s*a,h*l+s*o,r*l*l+i,0,0,0,0,1),this}makeScale(t,e,i){return this.set(t,0,0,0,0,e,0,0,0,0,i,0,0,0,0,1),this}makeShear(t,e,i,s,r,o){return this.set(1,i,r,0,t,1,o,0,e,s,1,0,0,0,0,1),this}compose(t,e,i){let s=this.elements,r=e._x,o=e._y,a=e._z,l=e._w,c=r+r,h=o+o,u=a+a,d=r*c,f=r*h,p=r*u,_=o*h,m=o*u,g=a*u,y=l*c,b=l*h,x=l*u,S=i.x,E=i.y,C=i.z;return s[0]=(1-(_+g))*S,s[1]=(f+x)*S,s[2]=(p-b)*S,s[3]=0,s[4]=(f-x)*E,s[5]=(1-(d+g))*E,s[6]=(m+y)*E,s[7]=0,s[8]=(p+b)*C,s[9]=(m-y)*C,s[10]=(1-(d+_))*C,s[11]=0,s[12]=t.x,s[13]=t.y,s[14]=t.z,s[15]=1,this}decompose(t,e,i){let s=this.elements;t.x=s[12],t.y=s[13],t.z=s[14];let r=this.determinantAffine();if(r===0)return i.set(1,1,1),e.identity(),this;let o=Ks.set(s[0],s[1],s[2]).length(),a=Ks.set(s[4],s[5],s[6]).length(),l=Ks.set(s[8],s[9],s[10]).length();r<0&&(o=-o),oi.copy(this);let c=1/o,h=1/a,u=1/l;return oi.elements[0]*=c,oi.elements[1]*=c,oi.elements[2]*=c,oi.elements[4]*=h,oi.elements[5]*=h,oi.elements[6]*=h,oi.elements[8]*=u,oi.elements[9]*=u,oi.elements[10]*=u,e.setFromRotationMatrix(oi),i.x=o,i.y=a,i.z=l,this}makePerspective(t,e,i,s,r,o,a=ci,l=!1){let c=this.elements,h=2*r/(e-t),u=2*r/(i-s),d=(e+t)/(e-t),f=(i+s)/(i-s),p,_;if(l)p=r/(o-r),_=o*r/(o-r);else if(a===ci)p=-(o+r)/(o-r),_=-2*o*r/(o-r);else if(a===pr)p=-o/(o-r),_=-o*r/(o-r);else throw new Error("THREE.Matrix4.makePerspective(): Invalid coordinate system: "+a);return c[0]=h,c[4]=0,c[8]=d,c[12]=0,c[1]=0,c[5]=u,c[9]=f,c[13]=0,c[2]=0,c[6]=0,c[10]=p,c[14]=_,c[3]=0,c[7]=0,c[11]=-1,c[15]=0,this}makeOrthographic(t,e,i,s,r,o,a=ci,l=!1){let c=this.elements,h=2/(e-t),u=2/(i-s),d=-(e+t)/(e-t),f=-(i+s)/(i-s),p,_;if(l)p=1/(o-r),_=o/(o-r);else if(a===ci)p=-2/(o-r),_=-(o+r)/(o-r);else if(a===pr)p=-1/(o-r),_=-r/(o-r);else throw new Error("THREE.Matrix4.makeOrthographic(): Invalid coordinate system: "+a);return c[0]=h,c[4]=0,c[8]=0,c[12]=d,c[1]=0,c[5]=u,c[9]=0,c[13]=f,c[2]=0,c[6]=0,c[10]=p,c[14]=_,c[3]=0,c[7]=0,c[11]=0,c[15]=1,this}equals(t){let e=this.elements,i=t.elements;for(let s=0;s<16;s++)if(e[s]!==i[s])return!1;return!0}fromArray(t,e=0){for(let i=0;i<16;i++)this.elements[i]=t[i+e];return this}toArray(t=[],e=0){let i=this.elements;return t[e]=i[0],t[e+1]=i[1],t[e+2]=i[2],t[e+3]=i[3],t[e+4]=i[4],t[e+5]=i[5],t[e+6]=i[6],t[e+7]=i[7],t[e+8]=i[8],t[e+9]=i[9],t[e+10]=i[10],t[e+11]=i[11],t[e+12]=i[12],t[e+13]=i[13],t[e+14]=i[14],t[e+15]=i[15],t}},Ks=new D,oi=new pe,r0=new D(0,0,0),o0=new D(1,1,1),ji=new D,sa=new D,Vn=new D,Xu=new pe,qu=new Mn,ui=class n{constructor(t=0,e=0,i=0,s=n.DEFAULT_ORDER){this.isEuler=!0,this._x=t,this._y=e,this._z=i,this._order=s}get x(){return this._x}set x(t){this._x=t,this._onChangeCallback()}get y(){return this._y}set y(t){this._y=t,this._onChangeCallback()}get z(){return this._z}set z(t){this._z=t,this._onChangeCallback()}get order(){return this._order}set order(t){this._order=t,this._onChangeCallback()}set(t,e,i,s=this._order){return this._x=t,this._y=e,this._z=i,this._order=s,this._onChangeCallback(),this}clone(){return new this.constructor(this._x,this._y,this._z,this._order)}copy(t){return this._x=t._x,this._y=t._y,this._z=t._z,this._order=t._order,this._onChangeCallback(),this}setFromRotationMatrix(t,e=this._order,i=!0){let s=t.elements,r=s[0],o=s[4],a=s[8],l=s[1],c=s[5],h=s[9],u=s[2],d=s[6],f=s[10];switch(e){case"XYZ":this._y=Math.asin(ne(a,-1,1)),Math.abs(a)<.9999999?(this._x=Math.atan2(-h,f),this._z=Math.atan2(-o,r)):(this._x=Math.atan2(d,c),this._z=0);break;case"YXZ":this._x=Math.asin(-ne(h,-1,1)),Math.abs(h)<.9999999?(this._y=Math.atan2(a,f),this._z=Math.atan2(l,c)):(this._y=Math.atan2(-u,r),this._z=0);break;case"ZXY":this._x=Math.asin(ne(d,-1,1)),Math.abs(d)<.9999999?(this._y=Math.atan2(-u,f),this._z=Math.atan2(-o,c)):(this._y=0,this._z=Math.atan2(l,r));break;case"ZYX":this._y=Math.asin(-ne(u,-1,1)),Math.abs(u)<.9999999?(this._x=Math.atan2(d,f),this._z=Math.atan2(l,r)):(this._x=0,this._z=Math.atan2(-o,c));break;case"YZX":this._z=Math.asin(ne(l,-1,1)),Math.abs(l)<.9999999?(this._x=Math.atan2(-h,c),this._y=Math.atan2(-u,r)):(this._x=0,this._y=Math.atan2(a,f));break;case"XZY":this._z=Math.asin(-ne(o,-1,1)),Math.abs(o)<.9999999?(this._x=Math.atan2(d,c),this._y=Math.atan2(a,r)):(this._x=Math.atan2(-h,f),this._y=0);break;default:Yt("Euler: .setFromRotationMatrix() encountered an unknown order: "+e)}return this._order=e,i===!0&&this._onChangeCallback(),this}setFromQuaternion(t,e,i){return Xu.makeRotationFromQuaternion(t),this.setFromRotationMatrix(Xu,e,i)}setFromVector3(t,e=this._order){return this.set(t.x,t.y,t.z,e)}reorder(t){return qu.setFromEuler(this),this.setFromQuaternion(qu,t)}equals(t){return t._x===this._x&&t._y===this._y&&t._z===this._z&&t._order===this._order}fromArray(t){return this._x=t[0],this._y=t[1],this._z=t[2],t[3]!==void 0&&(this._order=t[3]),this._onChangeCallback(),this}toArray(t=[],e=0){return t[e]=this._x,t[e+1]=this._y,t[e+2]=this._z,t[e+3]=this._order,t}_onChange(t){return this._onChangeCallback=t,this}_onChangeCallback(){}*[Symbol.iterator](){yield this._x,yield this._y,yield this._z,yield this._order}};ui.DEFAULT_ORDER="XYZ";var yr=class{constructor(){this.mask=1}set(t){this.mask=(1<<t|0)>>>0}enable(t){this.mask|=1<<t|0}enableAll(){this.mask=-1}toggle(t){this.mask^=1<<t|0}disable(t){this.mask&=~(1<<t|0)}disableAll(){this.mask=0}test(t){return(this.mask&t.mask)!==0}isEnabled(t){return(this.mask&(1<<t|0))!==0}},a0=0,Yu=new D,js=new Mn,ki=new pe,ra=new D,Yr=new D,l0=new D,c0=new Mn,Zu=new D(1,0,0),Ju=new D(0,1,0),$u=new D(0,0,1),Ku={type:"added"},h0={type:"removed"},Qs={type:"childadded",child:null},Ic={type:"childremoved",child:null},qe=class n extends hi{constructor(){super(),this.isObject3D=!0,Object.defineProperty(this,"id",{value:a0++}),this.uuid=zs(),this.name="",this.type="Object3D",this.parent=null,this.children=[],this.up=n.DEFAULT_UP.clone();let t=new D,e=new ui,i=new Mn,s=new D(1,1,1);function r(){i.setFromEuler(e,!1)}function o(){e.setFromQuaternion(i,void 0,!1)}e._onChange(r),i._onChange(o),Object.defineProperties(this,{position:{configurable:!0,enumerable:!0,value:t},rotation:{configurable:!0,enumerable:!0,value:e},quaternion:{configurable:!0,enumerable:!0,value:i},scale:{configurable:!0,enumerable:!0,value:s},modelViewMatrix:{value:new pe},normalMatrix:{value:new Qt}}),this.matrix=new pe,this.matrixWorld=new pe,this.matrixAutoUpdate=n.DEFAULT_MATRIX_AUTO_UPDATE,this.matrixWorldAutoUpdate=n.DEFAULT_MATRIX_WORLD_AUTO_UPDATE,this.matrixWorldNeedsUpdate=!1,this.layers=new yr,this.visible=!0,this.castShadow=!1,this.receiveShadow=!1,this.frustumCulled=!0,this.renderOrder=0,this.animations=[],this.customDepthMaterial=void 0,this.customDistanceMaterial=void 0,this.static=!1,this.userData={},this.pivot=null}onBeforeShadow(){}onAfterShadow(){}onBeforeRender(){}onAfterRender(){}applyMatrix4(t){this.matrixAutoUpdate&&this.updateMatrix(),this.matrix.premultiply(t),this.matrix.decompose(this.position,this.quaternion,this.scale)}applyQuaternion(t){return this.quaternion.premultiply(t),this}setRotationFromAxisAngle(t,e){this.quaternion.setFromAxisAngle(t,e)}setRotationFromEuler(t){this.quaternion.setFromEuler(t,!0)}setRotationFromMatrix(t){this.quaternion.setFromRotationMatrix(t)}setRotationFromQuaternion(t){this.quaternion.copy(t)}rotateOnAxis(t,e){return js.setFromAxisAngle(t,e),this.quaternion.multiply(js),this}rotateOnWorldAxis(t,e){return js.setFromAxisAngle(t,e),this.quaternion.premultiply(js),this}rotateX(t){return this.rotateOnAxis(Zu,t)}rotateY(t){return this.rotateOnAxis(Ju,t)}rotateZ(t){return this.rotateOnAxis($u,t)}translateOnAxis(t,e){return Yu.copy(t).applyQuaternion(this.quaternion),this.position.add(Yu.multiplyScalar(e)),this}translateX(t){return this.translateOnAxis(Zu,t)}translateY(t){return this.translateOnAxis(Ju,t)}translateZ(t){return this.translateOnAxis($u,t)}localToWorld(t){return this.updateWorldMatrix(!0,!1),t.applyMatrix4(this.matrixWorld)}worldToLocal(t){return this.updateWorldMatrix(!0,!1),t.applyMatrix4(ki.copy(this.matrixWorld).invert())}lookAt(t,e,i){t.isVector3?ra.copy(t):ra.set(t,e,i);let s=this.parent;this.updateWorldMatrix(!0,!1),Yr.setFromMatrixPosition(this.matrixWorld),this.isCamera||this.isLight?ki.lookAt(Yr,ra,this.up):ki.lookAt(ra,Yr,this.up),this.quaternion.setFromRotationMatrix(ki),s&&(ki.extractRotation(s.matrixWorld),js.setFromRotationMatrix(ki),this.quaternion.premultiply(js.invert()))}add(t){if(arguments.length>1){for(let e=0;e<arguments.length;e++)this.add(arguments[e]);return this}return t===this?(Jt("Object3D.add: object can't be added as a child of itself.",t),this):(t&&t.isObject3D?(t.removeFromParent(),t.parent=this,this.children.push(t),t.dispatchEvent(Ku),Qs.child=t,this.dispatchEvent(Qs),Qs.child=null):Jt("Object3D.add: object not an instance of THREE.Object3D.",t),this)}remove(t){if(arguments.length>1){for(let i=0;i<arguments.length;i++)this.remove(arguments[i]);return this}let e=this.children.indexOf(t);return e!==-1&&(t.parent=null,this.children.splice(e,1),t.dispatchEvent(h0),Ic.child=t,this.dispatchEvent(Ic),Ic.child=null),this}removeFromParent(){let t=this.parent;return t!==null&&t.remove(this),this}clear(){return this.remove(...this.children)}attach(t){return this.updateWorldMatrix(!0,!1),ki.copy(this.matrixWorld).invert(),t.parent!==null&&(t.parent.updateWorldMatrix(!0,!1),ki.multiply(t.parent.matrixWorld)),t.applyMatrix4(ki),t.removeFromParent(),t.parent=this,this.children.push(t),t.updateWorldMatrix(!1,!0),t.dispatchEvent(Ku),Qs.child=t,this.dispatchEvent(Qs),Qs.child=null,this}getObjectById(t){return this.getObjectByProperty("id",t)}getObjectByName(t){return this.getObjectByProperty("name",t)}getObjectByProperty(t,e){if(this[t]===e)return this;for(let i=0,s=this.children.length;i<s;i++){let o=this.children[i].getObjectByProperty(t,e);if(o!==void 0)return o}}getObjectsByProperty(t,e,i=[]){this[t]===e&&i.push(this);let s=this.children;for(let r=0,o=s.length;r<o;r++)s[r].getObjectsByProperty(t,e,i);return i}getWorldPosition(t){return this.updateWorldMatrix(!0,!1),t.setFromMatrixPosition(this.matrixWorld)}getWorldQuaternion(t){return this.updateWorldMatrix(!0,!1),this.matrixWorld.decompose(Yr,t,l0),t}getWorldScale(t){return this.updateWorldMatrix(!0,!1),this.matrixWorld.decompose(Yr,c0,t),t}getWorldDirection(t){this.updateWorldMatrix(!0,!1);let e=this.matrixWorld.elements;return t.set(e[8],e[9],e[10]).normalize()}raycast(){}intersectsFrustum(){}traverse(t){t(this);let e=this.children;for(let i=0,s=e.length;i<s;i++)e[i].traverse(t)}traverseVisible(t){if(this.visible===!1)return;t(this);let e=this.children;for(let i=0,s=e.length;i<s;i++)e[i].traverseVisible(t)}traverseAncestors(t){let e=this.parent;e!==null&&(t(e),e.traverseAncestors(t))}updateMatrix(){this.matrix.compose(this.position,this.quaternion,this.scale);let t=this.pivot;if(t!==null){let e=t.x,i=t.y,s=t.z,r=this.matrix.elements;r[12]+=e-r[0]*e-r[4]*i-r[8]*s,r[13]+=i-r[1]*e-r[5]*i-r[9]*s,r[14]+=s-r[2]*e-r[6]*i-r[10]*s}this.matrixWorldNeedsUpdate=!0}updateMatrixWorld(t){this.matrixAutoUpdate&&this.updateMatrix(),(this.matrixWorldNeedsUpdate||t)&&(this.matrixWorldAutoUpdate===!0&&(this.parent===null?this.matrixWorld.copy(this.matrix):this.matrixWorld.multiplyMatrices(this.parent.matrixWorld,this.matrix)),this.matrixWorldNeedsUpdate=!1,t=!0);let e=this.children;for(let i=0,s=e.length;i<s;i++)e[i].updateMatrixWorld(t)}updateWorldMatrix(t,e,i=!1){let s=this.parent;if(t===!0&&s!==null&&s.updateWorldMatrix(!0,!1),this.matrixAutoUpdate&&this.updateMatrix(),(this.matrixWorldNeedsUpdate||i)&&(this.matrixWorldAutoUpdate===!0&&(this.parent===null?this.matrixWorld.copy(this.matrix):this.matrixWorld.multiplyMatrices(this.parent.matrixWorld,this.matrix)),this.matrixWorldNeedsUpdate=!1,i=!0),e===!0){let r=this.children;for(let o=0,a=r.length;o<a;o++)r[o].updateWorldMatrix(!1,!0,i)}}toJSON(t){let e=t===void 0||typeof t=="string",i={};e&&(t={geometries:{},materials:{},textures:{},images:{},shapes:{},skeletons:{},animations:{},nodes:{}},i.metadata={version:4.7,type:"Object",generator:"Object3D.toJSON"});let s={};s.uuid=this.uuid,s.type=this.type,s.name=this.name,s.castShadow=this.castShadow,s.receiveShadow=this.receiveShadow,s.visible=this.visible,s.frustumCulled=this.frustumCulled,s.renderOrder=this.renderOrder,s.static=this.static,s.matrixAutoUpdate=this.matrixAutoUpdate,Object.keys(this.userData).length>0&&(s.userData=this.userData),s.layers=this.layers.mask,s.matrix=this.matrix.toArray(),s.up=this.up.toArray(),this.pivot!==null&&(s.pivot=this.pivot.toArray()),this.morphTargetDictionary!==void 0&&(s.morphTargetDictionary=Object.assign({},this.morphTargetDictionary)),this.morphTargetInfluences!==void 0&&(s.morphTargetInfluences=this.morphTargetInfluences.slice()),this.isInstancedMesh&&(s.type="InstancedMesh",s.count=this.count,s.instanceMatrix=this.instanceMatrix.toJSON(),this.instanceColor!==null&&(s.instanceColor=this.instanceColor.toJSON())),this.isBatchedMesh&&(s.type="BatchedMesh",s.perObjectFrustumCulled=this.perObjectFrustumCulled,s.sortObjects=this.sortObjects,s.drawRanges=this._drawRanges,s.reservedRanges=this._reservedRanges,s.geometryInfo=this._geometryInfo.map(a=>({...a,boundingBox:a.boundingBox?a.boundingBox.toJSON():void 0,boundingSphere:a.boundingSphere?a.boundingSphere.toJSON():void 0})),s.instanceInfo=this._instanceInfo.map(a=>({...a})),s.availableInstanceIds=this._availableInstanceIds.slice(),s.availableGeometryIds=this._availableGeometryIds.slice(),s.nextIndexStart=this._nextIndexStart,s.nextVertexStart=this._nextVertexStart,s.geometryCount=this._geometryCount,s.maxInstanceCount=this._maxInstanceCount,s.maxVertexCount=this._maxVertexCount,s.maxIndexCount=this._maxIndexCount,s.geometryInitialized=this._geometryInitialized,s.matricesTexture=this._matricesTexture.toJSON(t),s.indirectTexture=this._indirectTexture.toJSON(t),this._colorsTexture!==null&&(s.colorsTexture=this._colorsTexture.toJSON(t)),this.boundingSphere!==null&&(s.boundingSphere=this.boundingSphere.toJSON()),this.boundingBox!==null&&(s.boundingBox=this.boundingBox.toJSON()));function r(a,l){return a[l.uuid]===void 0&&(a[l.uuid]=l.toJSON(t)),l.uuid}if(this.isScene)this.background&&(this.background.isColor?s.background=this.background.toJSON():this.background.isTexture&&(s.background=this.background.toJSON(t).uuid)),this.environment&&this.environment.isTexture&&this.environment.isRenderTargetTexture!==!0&&(s.environment=this.environment.toJSON(t).uuid);else if(this.isMesh||this.isLine||this.isPoints){s.geometry=r(t.geometries,this.geometry);let a=this.geometry.parameters;if(a!==void 0&&a.shapes!==void 0){let l=a.shapes;if(Array.isArray(l))for(let c=0,h=l.length;c<h;c++){let u=l[c];r(t.shapes,u)}else r(t.shapes,l)}}if(this.isSkinnedMesh&&(s.bindMode=this.bindMode,s.bindMatrix=this.bindMatrix.toArray(),this.skeleton!==void 0&&(r(t.skeletons,this.skeleton),s.skeleton=this.skeleton.uuid)),this.material!==void 0)if(Array.isArray(this.material)){let a=[];for(let l=0,c=this.material.length;l<c;l++)a.push(r(t.materials,this.material[l]));s.material=a}else s.material=r(t.materials,this.material);if(this.children.length>0){s.children=[];for(let a=0;a<this.children.length;a++)s.children.push(this.children[a].toJSON(t).object)}if(this.animations.length>0){s.animations=[];for(let a=0;a<this.animations.length;a++){let l=this.animations[a];s.animations.push(r(t.animations,l))}}if(e){let a=o(t.geometries),l=o(t.materials),c=o(t.textures),h=o(t.images),u=o(t.shapes),d=o(t.skeletons),f=o(t.animations),p=o(t.nodes);a.length>0&&(i.geometries=a),l.length>0&&(i.materials=l),c.length>0&&(i.textures=c),h.length>0&&(i.images=h),u.length>0&&(i.shapes=u),d.length>0&&(i.skeletons=d),f.length>0&&(i.animations=f),p.length>0&&(i.nodes=p)}return i.object=s,i;function o(a){let l=[];for(let c in a){let h=a[c];delete h.metadata,l.push(h)}return l}}clone(t){return new this.constructor().copy(this,t)}copy(t,e=!0){if(this.name=t.name,this.up.copy(t.up),this.position.copy(t.position),this.rotation.order=t.rotation.order,this.quaternion.copy(t.quaternion),this.scale.copy(t.scale),this.pivot=t.pivot!==null?t.pivot.clone():null,this.matrix.copy(t.matrix),this.matrixWorld.copy(t.matrixWorld),this.matrixAutoUpdate=t.matrixAutoUpdate,this.matrixWorldAutoUpdate=t.matrixWorldAutoUpdate,this.matrixWorldNeedsUpdate=t.matrixWorldNeedsUpdate,this.layers.mask=t.layers.mask,this.visible=t.visible,this.castShadow=t.castShadow,this.receiveShadow=t.receiveShadow,this.frustumCulled=t.frustumCulled,this.renderOrder=t.renderOrder,this.static=t.static,this.animations=t.animations.slice(),this.userData=JSON.parse(JSON.stringify(t.userData)),e===!0)for(let i=0;i<t.children.length;i++){let s=t.children[i];this.add(s.clone())}return this}dispose(){this.dispatchEvent({type:"dispose"})}};qe.DEFAULT_UP=new D(0,1,0);qe.DEFAULT_MATRIX_AUTO_UPDATE=!0;qe.DEFAULT_MATRIX_WORLD_AUTO_UPDATE=!0;var he=class extends qe{constructor(){super(),this.isGroup=!0,this.type="Group"}},u0={type:"move"},vr=class{constructor(){this._targetRay=null,this._grip=null,this._hand=null}getHandSpace(){return this._hand===null&&(this._hand=new he,this._hand.matrixAutoUpdate=!1,this._hand.visible=!1,this._hand.joints={},this._hand.inputState={pinching:!1}),this._hand}getTargetRaySpace(){return this._targetRay===null&&(this._targetRay=new he,this._targetRay.matrixAutoUpdate=!1,this._targetRay.visible=!1,this._targetRay.hasLinearVelocity=!1,this._targetRay.linearVelocity=new D,this._targetRay.hasAngularVelocity=!1,this._targetRay.angularVelocity=new D),this._targetRay}getGripSpace(){return this._grip===null&&(this._grip=new he,this._grip.matrixAutoUpdate=!1,this._grip.visible=!1,this._grip.hasLinearVelocity=!1,this._grip.linearVelocity=new D,this._grip.hasAngularVelocity=!1,this._grip.angularVelocity=new D,this._grip.eventsEnabled=!1),this._grip}dispatchEvent(t){return this._targetRay!==null&&this._targetRay.dispatchEvent(t),this._grip!==null&&this._grip.dispatchEvent(t),this._hand!==null&&this._hand.dispatchEvent(t),this}connect(t){if(t&&t.hand){let e=this._hand;if(e)for(let i of t.hand.values())this._getHandJoint(e,i)}return this.dispatchEvent({type:"connected",data:t}),this}disconnect(t){return this.dispatchEvent({type:"disconnected",data:t}),this._targetRay!==null&&(this._targetRay.visible=!1),this._grip!==null&&(this._grip.visible=!1),this._hand!==null&&(this._hand.visible=!1),this}update(t,e,i){let s=null,r=null,o=null,a=this._targetRay,l=this._grip,c=this._hand;if(t&&e.session.visibilityState!=="visible-blurred"){if(c&&t.hand){o=!0;for(let _ of t.hand.values()){let m=e.getJointPose(_,i),g=this._getHandJoint(c,_);m!==null&&(g.matrix.fromArray(m.transform.matrix),g.matrix.decompose(g.position,g.rotation,g.scale),g.matrixWorldNeedsUpdate=!0,g.jointRadius=m.radius),g.visible=m!==null}let h=c.joints["index-finger-tip"],u=c.joints["thumb-tip"],d=h.position.distanceTo(u.position),f=.02,p=.005;c.inputState.pinching&&d>f+p?(c.inputState.pinching=!1,this.dispatchEvent({type:"pinchend",handedness:t.handedness,target:this})):!c.inputState.pinching&&d<=f-p&&(c.inputState.pinching=!0,this.dispatchEvent({type:"pinchstart",handedness:t.handedness,target:this}))}else l!==null&&t.gripSpace&&(r=e.getPose(t.gripSpace,i),r!==null&&(l.matrix.fromArray(r.transform.matrix),l.matrix.decompose(l.position,l.rotation,l.scale),l.matrixWorldNeedsUpdate=!0,r.linearVelocity?(l.hasLinearVelocity=!0,l.linearVelocity.copy(r.linearVelocity)):l.hasLinearVelocity=!1,r.angularVelocity?(l.hasAngularVelocity=!0,l.angularVelocity.copy(r.angularVelocity)):l.hasAngularVelocity=!1,l.eventsEnabled&&l.dispatchEvent({type:"gripUpdated",data:t,target:this})));a!==null&&(s=e.getPose(t.targetRaySpace,i),s===null&&r!==null&&(s=r),s!==null&&(a.matrix.fromArray(s.transform.matrix),a.matrix.decompose(a.position,a.rotation,a.scale),a.matrixWorldNeedsUpdate=!0,s.linearVelocity?(a.hasLinearVelocity=!0,a.linearVelocity.copy(s.linearVelocity)):a.hasLinearVelocity=!1,s.angularVelocity?(a.hasAngularVelocity=!0,a.angularVelocity.copy(s.angularVelocity)):a.hasAngularVelocity=!1,this.dispatchEvent(u0)))}return a!==null&&(a.visible=s!==null),l!==null&&(l.visible=r!==null),c!==null&&(c.visible=o!==null),this}_getHandJoint(t,e){if(t.joints[e.jointName]===void 0){let i=new he;i.matrixAutoUpdate=!1,i.visible=!1,t.joints[e.jointName]=i,t.add(i)}return t.joints[e.jointName]}},of={aliceblue:15792383,antiquewhite:16444375,aqua:65535,aquamarine:8388564,azure:15794175,beige:16119260,bisque:16770244,black:0,blanchedalmond:16772045,blue:255,blueviolet:9055202,brown:10824234,burlywood:14596231,cadetblue:6266528,chartreuse:8388352,chocolate:13789470,coral:16744272,cornflowerblue:6591981,cornsilk:16775388,crimson:14423100,cyan:65535,darkblue:139,darkcyan:35723,darkgoldenrod:12092939,darkgray:11119017,darkgreen:25600,darkgrey:11119017,darkkhaki:12433259,darkmagenta:9109643,darkolivegreen:5597999,darkorange:16747520,darkorchid:10040012,darkred:9109504,darksalmon:15308410,darkseagreen:9419919,darkslateblue:4734347,darkslategray:3100495,darkslategrey:3100495,darkturquoise:52945,darkviolet:9699539,deeppink:16716947,deepskyblue:49151,dimgray:6908265,dimgrey:6908265,dodgerblue:2003199,firebrick:11674146,floralwhite:16775920,forestgreen:2263842,fuchsia:16711935,gainsboro:14474460,ghostwhite:16316671,gold:16766720,goldenrod:14329120,gray:8421504,green:32768,greenyellow:11403055,grey:8421504,honeydew:15794160,hotpink:16738740,indianred:13458524,indigo:4915330,ivory:16777200,khaki:15787660,lavender:15132410,lavenderblush:16773365,lawngreen:8190976,lemonchiffon:16775885,lightblue:11393254,lightcoral:15761536,lightcyan:14745599,lightgoldenrodyellow:16448210,lightgray:13882323,lightgreen:9498256,lightgrey:13882323,lightpink:16758465,lightsalmon:16752762,lightseagreen:2142890,lightskyblue:8900346,lightslategray:7833753,lightslategrey:7833753,lightsteelblue:11584734,lightyellow:16777184,lime:65280,limegreen:3329330,linen:16445670,magenta:16711935,maroon:8388608,mediumaquamarine:6737322,mediumblue:205,mediumorchid:12211667,mediumpurple:9662683,mediumseagreen:3978097,mediumslateblue:8087790,mediumspringgreen:64154,mediumturquoise:4772300,mediumvioletred:13047173,midnightblue:1644912,mintcream:16121850,mistyrose:16770273,moccasin:16770229,navajowhite:16768685,navy:128,oldlace:16643558,olive:8421376,olivedrab:7048739,orange:16753920,orangered:16729344,orchid:14315734,palegoldenrod:15657130,palegreen:10025880,paleturquoise:11529966,palevioletred:14381203,papayawhip:16773077,peachpuff:16767673,peru:13468991,pink:16761035,plum:14524637,powderblue:11591910,purple:8388736,rebeccapurple:6697881,red:16711680,rosybrown:12357519,royalblue:4286945,saddlebrown:9127187,salmon:16416882,sandybrown:16032864,seagreen:3050327,seashell:16774638,sienna:10506797,silver:12632256,skyblue:8900331,slateblue:6970061,slategray:7372944,slategrey:7372944,snow:16775930,springgreen:65407,steelblue:4620980,tan:13808780,teal:32896,thistle:14204888,tomato:16737095,turquoise:4251856,violet:15631086,wheat:16113331,white:16777215,whitesmoke:16119285,yellow:16776960,yellowgreen:10145074},Qi={h:0,s:0,l:0},oa={h:0,s:0,l:0};function Lc(n,t,e){return e<0&&(e+=1),e>1&&(e-=1),e<1/6?n+(t-n)*6*e:e<1/2?t:e<2/3?n+(t-n)*6*(2/3-e):n}var Gt=class{constructor(t,e,i){return this.isColor=!0,this.r=1,this.g=1,this.b=1,this.set(t,e,i)}set(t,e,i){if(e===void 0&&i===void 0){let s=t;s&&s.isColor?this.copy(s):typeof s=="number"?this.setHex(s):typeof s=="string"&&this.setStyle(s)}else this.setRGB(t,e,i);return this}setScalar(t){return this.r=t,this.g=t,this.b=t,this}setHex(t,e=Te){return t=Math.floor(t),this.r=(t>>16&255)/255,this.g=(t>>8&255)/255,this.b=(t&255)/255,de.colorSpaceToWorking(this,e),this}setRGB(t,e,i,s=de.workingColorSpace){return this.r=t,this.g=e,this.b=i,de.colorSpaceToWorking(this,s),this}setHSL(t,e,i,s=de.workingColorSpace){if(t=Lh(t,1),e=ne(e,0,1),i=ne(i,0,1),e===0)this.r=this.g=this.b=i;else{let r=i<=.5?i*(1+e):i+e-i*e,o=2*i-r;this.r=Lc(o,r,t+1/3),this.g=Lc(o,r,t),this.b=Lc(o,r,t-1/3)}return de.colorSpaceToWorking(this,s),this}setStyle(t,e=Te){function i(r){r!==void 0&&parseFloat(r)<1&&Yt("Color: Alpha component of "+t+" will be ignored.")}let s;if(s=/^(\w+)\(([^\)]*)\)/.exec(t)){let r,o=s[1],a=s[2];switch(o){case"rgb":case"rgba":if(r=/^\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*(?:,\s*(\d*\.?\d+)\s*)?$/.exec(a))return i(r[4]),this.setRGB(Math.min(255,parseInt(r[1],10))/255,Math.min(255,parseInt(r[2],10))/255,Math.min(255,parseInt(r[3],10))/255,e);if(r=/^\s*(\d+)\%\s*,\s*(\d+)\%\s*,\s*(\d+)\%\s*(?:,\s*(\d*\.?\d+)\s*)?$/.exec(a))return i(r[4]),this.setRGB(Math.min(100,parseInt(r[1],10))/100,Math.min(100,parseInt(r[2],10))/100,Math.min(100,parseInt(r[3],10))/100,e);break;case"hsl":case"hsla":if(r=/^\s*(\d*\.?\d+)\s*,\s*(\d*\.?\d+)\%\s*,\s*(\d*\.?\d+)\%\s*(?:,\s*(\d*\.?\d+)\s*)?$/.exec(a))return i(r[4]),this.setHSL(parseFloat(r[1])/360,parseFloat(r[2])/100,parseFloat(r[3])/100,e);break;default:Yt("Color: Unknown color model "+t)}}else if(s=/^\#([A-Fa-f\d]+)$/.exec(t)){let r=s[1],o=r.length;if(o===3)return this.setRGB(parseInt(r.charAt(0),16)/15,parseInt(r.charAt(1),16)/15,parseInt(r.charAt(2),16)/15,e);if(o===6)return this.setHex(parseInt(r,16),e);Yt("Color: Invalid hex color "+t)}else if(t&&t.length>0)return this.setColorName(t,e);return this}setColorName(t,e=Te){let i=of[t.toLowerCase()];return i!==void 0?this.setHex(i,e):Yt("Color: Unknown color "+t),this}clone(){return new this.constructor(this.r,this.g,this.b)}copy(t){return this.r=t.r,this.g=t.g,this.b=t.b,this}copySRGBToLinear(t){return this.r=Xi(t.r),this.g=Xi(t.g),this.b=Xi(t.b),this}copyLinearToSRGB(t){return this.r=dr(t.r),this.g=dr(t.g),this.b=dr(t.b),this}convertSRGBToLinear(){return this.copySRGBToLinear(this),this}convertLinearToSRGB(){return this.copyLinearToSRGB(this),this}getHex(t=Te){return de.workingToColorSpace(vn.copy(this),t),Math.round(ne(vn.r*255,0,255))*65536+Math.round(ne(vn.g*255,0,255))*256+Math.round(ne(vn.b*255,0,255))}getHexString(t=Te){return("000000"+this.getHex(t).toString(16)).slice(-6)}getHSL(t,e=de.workingColorSpace){de.workingToColorSpace(vn.copy(this),e);let i=vn.r,s=vn.g,r=vn.b,o=Math.max(i,s,r),a=Math.min(i,s,r),l,c,h=(a+o)/2;if(a===o)l=0,c=0;else{let u=o-a;switch(c=h<=.5?u/(o+a):u/(2-o-a),o){case i:l=(s-r)/u+(s<r?6:0);break;case s:l=(r-i)/u+2;break;case r:l=(i-s)/u+4;break}l/=6}return t.h=l,t.s=c,t.l=h,t}getRGB(t,e=de.workingColorSpace){return de.workingToColorSpace(vn.copy(this),e),t.r=vn.r,t.g=vn.g,t.b=vn.b,t}getStyle(t=Te){de.workingToColorSpace(vn.copy(this),t);let e=vn.r,i=vn.g,s=vn.b;return t!==Te?`color(${t} ${e.toFixed(3)} ${i.toFixed(3)} ${s.toFixed(3)})`:`rgb(${Math.round(e*255)},${Math.round(i*255)},${Math.round(s*255)})`}offsetHSL(t,e,i){return this.getHSL(Qi),this.setHSL(Qi.h+t,Qi.s+e,Qi.l+i)}add(t){return this.r+=t.r,this.g+=t.g,this.b+=t.b,this}addColors(t,e){return this.r=t.r+e.r,this.g=t.g+e.g,this.b=t.b+e.b,this}addScalar(t){return this.r+=t,this.g+=t,this.b+=t,this}sub(t){return this.r=Math.max(0,this.r-t.r),this.g=Math.max(0,this.g-t.g),this.b=Math.max(0,this.b-t.b),this}multiply(t){return this.r*=t.r,this.g*=t.g,this.b*=t.b,this}multiplyScalar(t){return this.r*=t,this.g*=t,this.b*=t,this}lerp(t,e){return this.r+=(t.r-this.r)*e,this.g+=(t.g-this.g)*e,this.b+=(t.b-this.b)*e,this}lerpColors(t,e,i){return this.r=t.r+(e.r-t.r)*i,this.g=t.g+(e.g-t.g)*i,this.b=t.b+(e.b-t.b)*i,this}lerpHSL(t,e){this.getHSL(Qi),t.getHSL(oa);let i=eo(Qi.h,oa.h,e),s=eo(Qi.s,oa.s,e),r=eo(Qi.l,oa.l,e);return this.setHSL(i,s,r),this}setFromVector3(t){return this.r=t.x,this.g=t.y,this.b=t.z,this}applyMatrix3(t){let e=this.r,i=this.g,s=this.b,r=t.elements;return this.r=r[0]*e+r[3]*i+r[6]*s,this.g=r[1]*e+r[4]*i+r[7]*s,this.b=r[2]*e+r[5]*i+r[8]*s,this}equals(t){return t.r===this.r&&t.g===this.g&&t.b===this.b}fromArray(t,e=0){return this.r=t[e],this.g=t[e+1],this.b=t[e+2],this}toArray(t=[],e=0){return t[e]=this.r,t[e+1]=this.g,t[e+2]=this.b,t}fromBufferAttribute(t,e){return this.r=t.getX(e),this.g=t.getY(e),this.b=t.getZ(e),this}toJSON(){return this.getHex()}*[Symbol.iterator](){yield this.r,yield this.g,yield this.b}},vn=new Gt;Gt.NAMES=of;var lo=class extends qe{constructor(){super(),this.isScene=!0,this.type="Scene",this.background=null,this.environment=null,this.fog=null,this.backgroundBlurriness=0,this.backgroundIntensity=1,this.backgroundRotation=new ui,this.environmentIntensity=1,this.environmentRotation=new ui,this.overrideMaterial=null,typeof __THREE_DEVTOOLS__<"u"&&__THREE_DEVTOOLS__.dispatchEvent(new CustomEvent("observe",{detail:this}))}copy(t,e){return super.copy(t,e),t.background!==null&&(this.background=t.background.clone()),t.environment!==null&&(this.environment=t.environment.clone()),t.fog!==null&&(this.fog=t.fog.clone()),this.backgroundBlurriness=t.backgroundBlurriness,this.backgroundIntensity=t.backgroundIntensity,this.backgroundRotation.copy(t.backgroundRotation),this.environmentIntensity=t.environmentIntensity,this.environmentRotation.copy(t.environmentRotation),t.overrideMaterial!==null&&(this.overrideMaterial=t.overrideMaterial.clone()),this.matrixAutoUpdate=t.matrixAutoUpdate,this}toJSON(t){let e=super.toJSON(t);return this.fog!==null&&(e.object.fog=this.fog.toJSON()),e.object.backgroundBlurriness=this.backgroundBlurriness,e.object.backgroundIntensity=this.backgroundIntensity,e.object.backgroundRotation=this.backgroundRotation.toArray(),e.object.environmentIntensity=this.environmentIntensity,e.object.environmentRotation=this.environmentRotation.toArray(),e}},ai=new D,Hi=new D,Dc=new D,Vi=new D,tr=new D,er=new D,ju=new D,Uc=new D,Nc=new D,Fc=new D,Oc=new Be,Bc=new Be,zc=new Be,is=class n{constructor(t=new D,e=new D,i=new D){this.a=t,this.b=e,this.c=i}static getNormal(t,e,i,s){s.subVectors(i,e),ai.subVectors(t,e),s.cross(ai);let r=s.lengthSq();return r>0?s.multiplyScalar(1/Math.sqrt(r)):s.set(0,0,0)}static getBarycoord(t,e,i,s,r){ai.subVectors(s,e),Hi.subVectors(i,e),Dc.subVectors(t,e);let o=ai.dot(ai),a=ai.dot(Hi),l=ai.dot(Dc),c=Hi.dot(Hi),h=Hi.dot(Dc),u=o*c-a*a;if(u===0)return r.set(0,0,0),null;let d=1/u,f=(c*l-a*h)*d,p=(o*h-a*l)*d;return r.set(1-f-p,p,f)}static containsPoint(t,e,i,s){return this.getBarycoord(t,e,i,s,Vi)===null?!1:Vi.x>=0&&Vi.y>=0&&Vi.x+Vi.y<=1}static getInterpolation(t,e,i,s,r,o,a,l){return this.getBarycoord(t,e,i,s,Vi)===null?(l.x=0,l.y=0,"z"in l&&(l.z=0),"w"in l&&(l.w=0),null):(l.setScalar(0),l.addScaledVector(r,Vi.x),l.addScaledVector(o,Vi.y),l.addScaledVector(a,Vi.z),l)}static getInterpolatedAttribute(t,e,i,s,r,o){return Oc.setScalar(0),Bc.setScalar(0),zc.setScalar(0),Oc.fromBufferAttribute(t,e),Bc.fromBufferAttribute(t,i),zc.fromBufferAttribute(t,s),o.setScalar(0),o.addScaledVector(Oc,r.x),o.addScaledVector(Bc,r.y),o.addScaledVector(zc,r.z),o}static isFrontFacing(t,e,i,s){return ai.subVectors(i,e),Hi.subVectors(t,e),ai.cross(Hi).dot(s)<0}set(t,e,i){return this.a.copy(t),this.b.copy(e),this.c.copy(i),this}setFromPointsAndIndices(t,e,i,s){return this.a.copy(t[e]),this.b.copy(t[i]),this.c.copy(t[s]),this}setFromAttributeAndIndices(t,e,i,s){return this.a.fromBufferAttribute(t,e),this.b.fromBufferAttribute(t,i),this.c.fromBufferAttribute(t,s),this}clone(){return new this.constructor().copy(this)}copy(t){return this.a.copy(t.a),this.b.copy(t.b),this.c.copy(t.c),this}getArea(){return ai.subVectors(this.c,this.b),Hi.subVectors(this.a,this.b),ai.cross(Hi).length()*.5}getMidpoint(t){return t.addVectors(this.a,this.b).add(this.c).multiplyScalar(1/3)}getNormal(t){return n.getNormal(this.a,this.b,this.c,t)}getPlane(t){return t.setFromCoplanarPoints(this.a,this.b,this.c)}getBarycoord(t,e){return n.getBarycoord(t,this.a,this.b,this.c,e)}getInterpolation(t,e,i,s,r){return n.getInterpolation(t,this.a,this.b,this.c,e,i,s,r)}containsPoint(t){return n.containsPoint(t,this.a,this.b,this.c)}isFrontFacing(t){return n.isFrontFacing(this.a,this.b,this.c,t)}intersectsBox(t){return t.intersectsTriangle(this)}closestPointToPoint(t,e){let i=this.a,s=this.b,r=this.c,o,a;tr.subVectors(s,i),er.subVectors(r,i),Uc.subVectors(t,i);let l=tr.dot(Uc),c=er.dot(Uc);if(l<=0&&c<=0)return e.copy(i);Nc.subVectors(t,s);let h=tr.dot(Nc),u=er.dot(Nc);if(h>=0&&u<=h)return e.copy(s);let d=l*u-h*c;if(d<=0&&l>=0&&h<=0)return o=l/(l-h),e.copy(i).addScaledVector(tr,o);Fc.subVectors(t,r);let f=tr.dot(Fc),p=er.dot(Fc);if(p>=0&&f<=p)return e.copy(r);let _=f*c-l*p;if(_<=0&&c>=0&&p<=0)return a=c/(c-p),e.copy(i).addScaledVector(er,a);let m=h*p-f*u;if(m<=0&&u-h>=0&&f-p>=0)return ju.subVectors(r,s),a=(u-h)/(u-h+(f-p)),e.copy(s).addScaledVector(ju,a);let g=1/(m+_+d);return o=_*g,a=d*g,e.copy(i).addScaledVector(tr,o).addScaledVector(er,a)}equals(t){return t.a.equals(this.a)&&t.b.equals(this.b)&&t.c.equals(this.c)}},dn=class{constructor(t=new D(1/0,1/0,1/0),e=new D(-1/0,-1/0,-1/0)){this.isBox3=!0,this.min=t,this.max=e}set(t,e){return this.min.copy(t),this.max.copy(e),this}setFromArray(t){this.makeEmpty();for(let e=0,i=t.length;e<i;e+=3)this.expandByPoint(li.fromArray(t,e));return this}setFromBufferAttribute(t){this.makeEmpty();for(let e=0,i=t.count;e<i;e++)this.expandByPoint(li.fromBufferAttribute(t,e));return this}setFromPoints(t){this.makeEmpty();for(let e=0,i=t.length;e<i;e++)this.expandByPoint(t[e]);return this}setFromCenterAndSize(t,e){let i=li.copy(e).multiplyScalar(.5);return this.min.copy(t).sub(i),this.max.copy(t).add(i),this}setFromObject(t,e=!1){return this.makeEmpty(),this.expandByObject(t,e)}clone(){return new this.constructor().copy(this)}copy(t){return this.min.copy(t.min),this.max.copy(t.max),this}makeEmpty(){return this.min.x=this.min.y=this.min.z=1/0,this.max.x=this.max.y=this.max.z=-1/0,this}isEmpty(){return this.max.x<this.min.x||this.max.y<this.min.y||this.max.z<this.min.z}getCenter(t){return this.isEmpty()?t.set(0,0,0):t.addVectors(this.min,this.max).multiplyScalar(.5)}getSize(t){return this.isEmpty()?t.set(0,0,0):t.subVectors(this.max,this.min)}expandByPoint(t){return this.min.min(t),this.max.max(t),this}expandByVector(t){return this.min.sub(t),this.max.add(t),this}expandByScalar(t){return this.min.addScalar(-t),this.max.addScalar(t),this}expandByObject(t,e=!1){t.updateWorldMatrix(!1,!1);let i=t.geometry;if(i!==void 0){let r=i.getAttribute("position");if(e===!0&&r!==void 0&&t.isInstancedMesh!==!0)for(let o=0,a=r.count;o<a;o++)t.isMesh===!0?t.getVertexPosition(o,li):li.fromBufferAttribute(r,o),li.applyMatrix4(t.matrixWorld),this.expandByPoint(li);else t.boundingBox!==void 0?(t.boundingBox===null&&t.computeBoundingBox(),aa.copy(t.boundingBox)):(i.boundingBox===null&&i.computeBoundingBox(),aa.copy(i.boundingBox)),aa.applyMatrix4(t.matrixWorld),this.union(aa)}let s=t.children;for(let r=0,o=s.length;r<o;r++)this.expandByObject(s[r],e);return this}containsPoint(t){return t.x>=this.min.x&&t.x<=this.max.x&&t.y>=this.min.y&&t.y<=this.max.y&&t.z>=this.min.z&&t.z<=this.max.z}containsBox(t){return this.min.x<=t.min.x&&t.max.x<=this.max.x&&this.min.y<=t.min.y&&t.max.y<=this.max.y&&this.min.z<=t.min.z&&t.max.z<=this.max.z}getParameter(t,e){return e.set((t.x-this.min.x)/(this.max.x-this.min.x),(t.y-this.min.y)/(this.max.y-this.min.y),(t.z-this.min.z)/(this.max.z-this.min.z))}intersectsBox(t){return t.max.x>=this.min.x&&t.min.x<=this.max.x&&t.max.y>=this.min.y&&t.min.y<=this.max.y&&t.max.z>=this.min.z&&t.min.z<=this.max.z}intersectsSphere(t){return this.clampPoint(t.center,li),li.distanceToSquared(t.center)<=t.radius*t.radius}intersectsPlane(t){let e,i;return t.normal.x>0?(e=t.normal.x*this.min.x,i=t.normal.x*this.max.x):(e=t.normal.x*this.max.x,i=t.normal.x*this.min.x),t.normal.y>0?(e+=t.normal.y*this.min.y,i+=t.normal.y*this.max.y):(e+=t.normal.y*this.max.y,i+=t.normal.y*this.min.y),t.normal.z>0?(e+=t.normal.z*this.min.z,i+=t.normal.z*this.max.z):(e+=t.normal.z*this.max.z,i+=t.normal.z*this.min.z),e<=-t.constant&&i>=-t.constant}intersectsTriangle(t){if(this.isEmpty())return!1;this.getCenter(Zr),la.subVectors(this.max,Zr),nr.subVectors(t.a,Zr),ir.subVectors(t.b,Zr),sr.subVectors(t.c,Zr),ts.subVectors(ir,nr),es.subVectors(sr,ir),ws.subVectors(nr,sr);let e=[0,-ts.z,ts.y,0,-es.z,es.y,0,-ws.z,ws.y,ts.z,0,-ts.x,es.z,0,-es.x,ws.z,0,-ws.x,-ts.y,ts.x,0,-es.y,es.x,0,-ws.y,ws.x,0];return!kc(e,nr,ir,sr,la)||(e=[1,0,0,0,1,0,0,0,1],!kc(e,nr,ir,sr,la))?!1:(ca.crossVectors(ts,es),e=[ca.x,ca.y,ca.z],kc(e,nr,ir,sr,la))}clampPoint(t,e){return e.copy(t).clamp(this.min,this.max)}distanceToPoint(t){return this.clampPoint(t,li).distanceTo(t)}getBoundingSphere(t){return this.isEmpty()?t.makeEmpty():(this.getCenter(t.center),t.radius=this.getSize(li).length()*.5),t}intersect(t){return this.min.max(t.min),this.max.min(t.max),this.isEmpty()&&this.makeEmpty(),this}union(t){return this.min.min(t.min),this.max.max(t.max),this}applyMatrix4(t){return this.isEmpty()?this:(Gi[0].set(this.min.x,this.min.y,this.min.z).applyMatrix4(t),Gi[1].set(this.min.x,this.min.y,this.max.z).applyMatrix4(t),Gi[2].set(this.min.x,this.max.y,this.min.z).applyMatrix4(t),Gi[3].set(this.min.x,this.max.y,this.max.z).applyMatrix4(t),Gi[4].set(this.max.x,this.min.y,this.min.z).applyMatrix4(t),Gi[5].set(this.max.x,this.min.y,this.max.z).applyMatrix4(t),Gi[6].set(this.max.x,this.max.y,this.min.z).applyMatrix4(t),Gi[7].set(this.max.x,this.max.y,this.max.z).applyMatrix4(t),this.setFromPoints(Gi),this)}translate(t){return this.min.add(t),this.max.add(t),this}equals(t){return t.min.equals(this.min)&&t.max.equals(this.max)}toJSON(){return{min:this.min.toArray(),max:this.max.toArray()}}fromJSON(t){return this.min.fromArray(t.min),this.max.fromArray(t.max),this}},Gi=[new D,new D,new D,new D,new D,new D,new D,new D],li=new D,aa=new dn,nr=new D,ir=new D,sr=new D,ts=new D,es=new D,ws=new D,Zr=new D,la=new D,ca=new D,As=new D;function kc(n,t,e,i,s){for(let r=0,o=n.length-3;r<=o;r+=3){As.fromArray(n,r);let a=s.x*Math.abs(As.x)+s.y*Math.abs(As.y)+s.z*Math.abs(As.z),l=t.dot(As),c=e.dot(As),h=i.dot(As);if(Math.max(-Math.max(l,c,h),Math.min(l,c,h))>a)return!1}return!0}var $e=new D,ha=new at,d0=0,un=class extends hi{constructor(t,e,i=!1){if(super(),Array.isArray(t))throw new TypeError("THREE.BufferAttribute: array should be a Typed Array.");this.isBufferAttribute=!0,Object.defineProperty(this,"id",{value:d0++}),this.name="",this.array=t,this.itemSize=e,this.count=t!==void 0?t.length/e:0,this.normalized=i,this.usage=tf,this.updateRanges=[],this.gpuType=ti,this.version=0}onUploadCallback(){}set needsUpdate(t){t===!0&&this.version++}setUsage(t){return this.usage=t,this}addUpdateRange(t,e){this.updateRanges.push({start:t,count:e})}clearUpdateRanges(){this.updateRanges.length=0}copy(t){return this.name=t.name,this.array=new t.array.constructor(t.array),this.itemSize=t.itemSize,this.count=t.count,this.normalized=t.normalized,this.usage=t.usage,this.gpuType=t.gpuType,this}copyAt(t,e,i){t*=this.itemSize,i*=e.itemSize;for(let s=0,r=this.itemSize;s<r;s++)this.array[t+s]=e.array[i+s];return this}copyArray(t){return this.array.set(t),this}applyMatrix3(t){if(this.itemSize===2)for(let e=0,i=this.count;e<i;e++)ha.fromBufferAttribute(this,e),ha.applyMatrix3(t),this.setXY(e,ha.x,ha.y);else if(this.itemSize===3)for(let e=0,i=this.count;e<i;e++)$e.fromBufferAttribute(this,e),$e.applyMatrix3(t),this.setXYZ(e,$e.x,$e.y,$e.z);return this}applyMatrix4(t){for(let e=0,i=this.count;e<i;e++)$e.fromBufferAttribute(this,e),$e.applyMatrix4(t),this.setXYZ(e,$e.x,$e.y,$e.z);return this}applyNormalMatrix(t){for(let e=0,i=this.count;e<i;e++)$e.fromBufferAttribute(this,e),$e.applyNormalMatrix(t),this.setXYZ(e,$e.x,$e.y,$e.z);return this}transformDirection(t){for(let e=0,i=this.count;e<i;e++)$e.fromBufferAttribute(this,e),$e.transformDirection(t),this.setXYZ(e,$e.x,$e.y,$e.z);return this}set(t,e=0){return this.array.set(t,e),this}getComponent(t,e){let i=this.array[t*this.itemSize+e];return this.normalized&&(i=ur(i,this.array)),i}setComponent(t,e,i){return this.normalized&&(i=Ln(i,this.array)),this.array[t*this.itemSize+e]=i,this}getX(t){let e=this.array[t*this.itemSize];return this.normalized&&(e=ur(e,this.array)),e}setX(t,e){return this.normalized&&(e=Ln(e,this.array)),this.array[t*this.itemSize]=e,this}getY(t){let e=this.array[t*this.itemSize+1];return this.normalized&&(e=ur(e,this.array)),e}setY(t,e){return this.normalized&&(e=Ln(e,this.array)),this.array[t*this.itemSize+1]=e,this}getZ(t){let e=this.array[t*this.itemSize+2];return this.normalized&&(e=ur(e,this.array)),e}setZ(t,e){return this.normalized&&(e=Ln(e,this.array)),this.array[t*this.itemSize+2]=e,this}getW(t){let e=this.array[t*this.itemSize+3];return this.normalized&&(e=ur(e,this.array)),e}setW(t,e){return this.normalized&&(e=Ln(e,this.array)),this.array[t*this.itemSize+3]=e,this}setXY(t,e,i){return t*=this.itemSize,this.normalized&&(e=Ln(e,this.array),i=Ln(i,this.array)),this.array[t+0]=e,this.array[t+1]=i,this}setXYZ(t,e,i,s){return t*=this.itemSize,this.normalized&&(e=Ln(e,this.array),i=Ln(i,this.array),s=Ln(s,this.array)),this.array[t+0]=e,this.array[t+1]=i,this.array[t+2]=s,this}setXYZW(t,e,i,s,r){return t*=this.itemSize,this.normalized&&(e=Ln(e,this.array),i=Ln(i,this.array),s=Ln(s,this.array),r=Ln(r,this.array)),this.array[t+0]=e,this.array[t+1]=i,this.array[t+2]=s,this.array[t+3]=r,this}onUpload(t){return this.onUploadCallback=t,this}clone(){return new this.constructor(this.array,this.itemSize).copy(this)}toJSON(){let t={itemSize:this.itemSize,type:this.array.constructor.name,array:Array.from(this.array),normalized:this.normalized};return t.name=this.name,t.usage=this.usage,t.gpuType=this.gpuType,t}dispose(){this.dispatchEvent({type:"dispose"})}};var co=class extends un{constructor(t,e,i){super(new Uint16Array(t),e,i)}};var ho=class extends un{constructor(t,e,i){super(new Uint32Array(t),e,i)}};var Kt=class extends un{constructor(t,e,i){super(new Float32Array(t),e,i)}},f0=new dn,Jr=new D,Hc=new D,Bn=class{constructor(t=new D,e=-1){this.isSphere=!0,this.center=t,this.radius=e}set(t,e){return this.center.copy(t),this.radius=e,this}setFromPoints(t,e){let i=this.center;e!==void 0?i.copy(e):f0.setFromPoints(t).getCenter(i);let s=0;for(let r=0,o=t.length;r<o;r++)s=Math.max(s,i.distanceToSquared(t[r]));return this.radius=Math.sqrt(s),this}copy(t){return this.center.copy(t.center),this.radius=t.radius,this}isEmpty(){return this.radius<0}makeEmpty(){return this.center.set(0,0,0),this.radius=-1,this}containsPoint(t){return t.distanceToSquared(this.center)<=this.radius*this.radius}distanceToPoint(t){return t.distanceTo(this.center)-this.radius}intersectsSphere(t){let e=this.radius+t.radius;return t.center.distanceToSquared(this.center)<=e*e}intersectsBox(t){return t.intersectsSphere(this)}intersectsPlane(t){return Math.abs(t.distanceToPoint(this.center))<=this.radius}clampPoint(t,e){let i=this.center.distanceToSquared(t);return e.copy(t),i>this.radius*this.radius&&(e.sub(this.center).normalize(),e.multiplyScalar(this.radius).add(this.center)),e}getBoundingBox(t){return this.isEmpty()?(t.makeEmpty(),t):(t.set(this.center,this.center),t.expandByScalar(this.radius),t)}applyMatrix4(t){return this.center.applyMatrix4(t),this.radius=this.radius*t.getMaxScaleOnAxis(),this}translate(t){return this.center.add(t),this}expandByPoint(t){if(this.isEmpty())return this.center.copy(t),this.radius=0,this;Jr.subVectors(t,this.center);let e=Jr.lengthSq();if(e>this.radius*this.radius){let i=Math.sqrt(e),s=(i-this.radius)*.5;this.center.addScaledVector(Jr,s/i),this.radius+=s}return this}union(t){return t.isEmpty()?this:this.isEmpty()?(this.copy(t),this):(this.center.equals(t.center)===!0?this.radius=Math.max(this.radius,t.radius):(Hc.subVectors(t.center,this.center).setLength(t.radius),this.expandByPoint(Jr.copy(t.center).add(Hc)),this.expandByPoint(Jr.copy(t.center).sub(Hc))),this)}equals(t){return t.center.equals(this.center)&&t.radius===this.radius}clone(){return new this.constructor().copy(this)}toJSON(){return{radius:this.radius,center:this.center.toArray()}}fromJSON(t){return this.radius=t.radius,this.center.fromArray(t.center),this}},p0=0,jn=new pe,Vc=new qe,rr=new D,Gn=new dn,$r=new dn,on=new D,Pe=class n extends hi{constructor(){super(),this.isBufferGeometry=!0,Object.defineProperty(this,"id",{value:p0++}),this.uuid=zs(),this.name="",this.type="BufferGeometry",this.index=null,this.indirect=null,this.indirectOffset=0,this.attributes={},this.morphAttributes={},this.morphTargetsRelative=!1,this.groups=[],this.boundingBox=null,this.boundingSphere=null,this.drawRange={start:0,count:1/0},this.userData={},this._transformed=!1}getIndex(){return this.index}setIndex(t){return Array.isArray(t)?this.index=new(Bp(t)?ho:co)(t,1):this.index=t,this}setIndirect(t,e=0){return this.indirect=t,this.indirectOffset=e,this}getIndirect(){return this.indirect}getAttribute(t){return this.attributes[t]}setAttribute(t,e){return this.attributes[t]=e,this}deleteAttribute(t){return delete this.attributes[t],this}hasAttribute(t){return this.attributes[t]!==void 0}addGroup(t,e,i=0){this.groups.push({start:t,count:e,materialIndex:i})}clearGroups(){this.groups=[]}setDrawRange(t,e){this.drawRange.start=t,this.drawRange.count=e}applyMatrix4(t){let e=this.attributes.position;e!==void 0&&(e.applyMatrix4(t),e.needsUpdate=!0);let i=this.attributes.normal;if(i!==void 0){let r=new Qt().getNormalMatrix(t);i.applyNormalMatrix(r),i.needsUpdate=!0}let s=this.attributes.tangent;return s!==void 0&&(s.transformDirection(t),s.needsUpdate=!0),this.boundingBox!==null&&this.computeBoundingBox(),this.boundingSphere!==null&&this.computeBoundingSphere(),this._transformed=!0,this}applyQuaternion(t){return jn.makeRotationFromQuaternion(t),this.applyMatrix4(jn),this}rotateX(t){return jn.makeRotationX(t),this.applyMatrix4(jn),this}rotateY(t){return jn.makeRotationY(t),this.applyMatrix4(jn),this}rotateZ(t){return jn.makeRotationZ(t),this.applyMatrix4(jn),this}translate(t,e,i){return jn.makeTranslation(t,e,i),this.applyMatrix4(jn),this}scale(t,e,i){return jn.makeScale(t,e,i),this.applyMatrix4(jn),this}lookAt(t){return Vc.lookAt(t),Vc.updateMatrix(),this.applyMatrix4(Vc.matrix),this}center(){return this.computeBoundingBox(),this.boundingBox.getCenter(rr).negate(),this.translate(rr.x,rr.y,rr.z),this}setFromPoints(t){let e=this.getAttribute("position");if(e===void 0){let i=[];for(let s=0,r=t.length;s<r;s++){let o=t[s];i.push(o.x,o.y,o.z||0)}this.setAttribute("position",new Kt(i,3))}else{let i=Math.min(t.length,e.count);for(let s=0;s<i;s++){let r=t[s];e.setXYZ(s,r.x,r.y,r.z||0)}t.length>e.count&&Yt("BufferGeometry: Buffer size too small for points data. Use .dispose() and create a new geometry."),e.needsUpdate=!0}return this}computeBoundingBox(){this.boundingBox===null&&(this.boundingBox=new dn);let t=this.attributes.position,e=this.morphAttributes.position;if(t&&t.isGLBufferAttribute){Jt("BufferGeometry.computeBoundingBox(): GLBufferAttribute requires a manual bounding box.",this),this.boundingBox.set(new D(-1/0,-1/0,-1/0),new D(1/0,1/0,1/0));return}if(t!==void 0){if(this.boundingBox.setFromBufferAttribute(t),e)for(let i=0,s=e.length;i<s;i++){let r=e[i];Gn.setFromBufferAttribute(r),this.morphTargetsRelative?(on.addVectors(this.boundingBox.min,Gn.min),this.boundingBox.expandByPoint(on),on.addVectors(this.boundingBox.max,Gn.max),this.boundingBox.expandByPoint(on)):(this.boundingBox.expandByPoint(Gn.min),this.boundingBox.expandByPoint(Gn.max))}}else this.boundingBox.makeEmpty();(isNaN(this.boundingBox.min.x)||isNaN(this.boundingBox.min.y)||isNaN(this.boundingBox.min.z))&&Jt('BufferGeometry.computeBoundingBox(): Computed min/max have NaN values. The "position" attribute is likely to have NaN values.',this)}computeBoundingSphere(){this.boundingSphere===null&&(this.boundingSphere=new Bn);let t=this.attributes.position,e=this.morphAttributes.position;if(t&&t.isGLBufferAttribute){Jt("BufferGeometry.computeBoundingSphere(): GLBufferAttribute requires a manual bounding sphere.",this),this.boundingSphere.set(new D,1/0);return}if(t){let i=this.boundingSphere.center;if(Gn.setFromBufferAttribute(t),e)for(let r=0,o=e.length;r<o;r++){let a=e[r];$r.setFromBufferAttribute(a),this.morphTargetsRelative?(on.addVectors(Gn.min,$r.min),Gn.expandByPoint(on),on.addVectors(Gn.max,$r.max),Gn.expandByPoint(on)):(Gn.expandByPoint($r.min),Gn.expandByPoint($r.max))}Gn.getCenter(i);let s=0;for(let r=0,o=t.count;r<o;r++)on.fromBufferAttribute(t,r),s=Math.max(s,i.distanceToSquared(on));if(e)for(let r=0,o=e.length;r<o;r++){let a=e[r],l=this.morphTargetsRelative;for(let c=0,h=a.count;c<h;c++)on.fromBufferAttribute(a,c),l&&(rr.fromBufferAttribute(t,c),on.add(rr)),s=Math.max(s,i.distanceToSquared(on))}this.boundingSphere.radius=Math.sqrt(s),isNaN(this.boundingSphere.radius)&&Jt('BufferGeometry.computeBoundingSphere(): Computed radius is NaN. The "position" attribute is likely to have NaN values.',this)}}computeTangents(){let t=this.index,e=this.attributes;if(t===null||e.position===void 0||e.normal===void 0||e.uv===void 0){Jt("BufferGeometry: .computeTangents() failed. Missing required attributes (index, position, normal or uv)");return}let i=e.position,s=e.normal,r=e.uv,o=this.getAttribute("tangent");(o===void 0||o.count!==i.count)&&(o=new un(new Float32Array(4*i.count),4),this.setAttribute("tangent",o));let a=[],l=[];for(let v=0;v<i.count;v++)a[v]=new D,l[v]=new D;let c=new D,h=new D,u=new D,d=new at,f=new at,p=new at,_=new D,m=new D;function g(v,w,A){c.fromBufferAttribute(i,v),h.fromBufferAttribute(i,w),u.fromBufferAttribute(i,A),d.fromBufferAttribute(r,v),f.fromBufferAttribute(r,w),p.fromBufferAttribute(r,A),h.sub(c),u.sub(c),f.sub(d),p.sub(d);let L=1/(f.x*p.y-p.x*f.y);isFinite(L)&&(_.copy(h).multiplyScalar(p.y).addScaledVector(u,-f.y).multiplyScalar(L),m.copy(u).multiplyScalar(f.x).addScaledVector(h,-p.x).multiplyScalar(L),a[v].add(_),a[w].add(_),a[A].add(_),l[v].add(m),l[w].add(m),l[A].add(m))}let y=this.groups;y.length===0&&(y=[{start:0,count:t.count}]);for(let v=0,w=y.length;v<w;++v){let A=y[v],L=A.start,U=A.count;for(let P=L,I=L+U;P<I;P+=3)g(t.getX(P+0),t.getX(P+1),t.getX(P+2))}let b=new D,x=new D,S=new D,E=new D;function C(v){S.fromBufferAttribute(s,v),E.copy(S);let w=a[v];b.copy(w),b.sub(S.multiplyScalar(S.dot(w))).normalize(),x.crossVectors(E,w);let L=x.dot(l[v])<0?-1:1;o.setXYZW(v,b.x,b.y,b.z,L)}for(let v=0,w=y.length;v<w;++v){let A=y[v],L=A.start,U=A.count;for(let P=L,I=L+U;P<I;P+=3)C(t.getX(P+0)),C(t.getX(P+1)),C(t.getX(P+2))}this._transformed=!0}computeVertexNormals(){let t=this.index,e=this.getAttribute("position");if(e!==void 0){let i=this.getAttribute("normal");if(i===void 0||i.count!==e.count)i=new un(new Float32Array(e.count*3),3),this.setAttribute("normal",i);else for(let d=0,f=i.count;d<f;d++)i.setXYZ(d,0,0,0);let s=new D,r=new D,o=new D,a=new D,l=new D,c=new D,h=new D,u=new D;if(t)for(let d=0,f=t.count;d<f;d+=3){let p=t.getX(d+0),_=t.getX(d+1),m=t.getX(d+2);s.fromBufferAttribute(e,p),r.fromBufferAttribute(e,_),o.fromBufferAttribute(e,m),h.subVectors(o,r),u.subVectors(s,r),h.cross(u),a.fromBufferAttribute(i,p),l.fromBufferAttribute(i,_),c.fromBufferAttribute(i,m),a.add(h),l.add(h),c.add(h),i.setXYZ(p,a.x,a.y,a.z),i.setXYZ(_,l.x,l.y,l.z),i.setXYZ(m,c.x,c.y,c.z)}else for(let d=0,f=e.count;d<f;d+=3)s.fromBufferAttribute(e,d+0),r.fromBufferAttribute(e,d+1),o.fromBufferAttribute(e,d+2),h.subVectors(o,r),u.subVectors(s,r),h.cross(u),i.setXYZ(d+0,h.x,h.y,h.z),i.setXYZ(d+1,h.x,h.y,h.z),i.setXYZ(d+2,h.x,h.y,h.z);this.normalizeNormals(),i.needsUpdate=!0}}normalizeNormals(){let t=this.attributes.normal;for(let e=0,i=t.count;e<i;e++)on.fromBufferAttribute(t,e),on.normalize(),t.setXYZ(e,on.x,on.y,on.z)}toNonIndexed(){function t(a,l){let c=a.array,h=a.itemSize,u=a.normalized,d=new c.constructor(l.length*h),f=0,p=0;for(let _=0,m=l.length;_<m;_++){a.isInterleavedBufferAttribute?f=l[_]*a.data.stride+a.offset:f=l[_]*h;for(let g=0;g<h;g++)d[p++]=c[f++]}return new un(d,h,u)}if(this.index===null)return Yt("BufferGeometry.toNonIndexed(): BufferGeometry is already non-indexed."),this;let e=new n,i=this.index.array,s=this.attributes;for(let a in s){let l=s[a],c=t(l,i);e.setAttribute(a,c)}let r=this.morphAttributes;for(let a in r){let l=[],c=r[a];for(let h=0,u=c.length;h<u;h++){let d=c[h],f=t(d,i);l.push(f)}e.morphAttributes[a]=l}e.morphTargetsRelative=this.morphTargetsRelative;let o=this.groups;for(let a=0,l=o.length;a<l;a++){let c=o[a];e.addGroup(c.start,c.count,c.materialIndex)}return e}toJSON(){let t={metadata:{version:4.7,type:"BufferGeometry",generator:"BufferGeometry.toJSON"}};if(t.uuid=this.uuid,t.type=this.parameters!==void 0&&this._transformed===!0?"BufferGeometry":this.type,t.name=this.name,Object.keys(this.userData).length>0&&(t.userData=this.userData),this.parameters!==void 0&&this._transformed!==!0){let l=this.parameters;for(let c in l)l[c]!==void 0&&(t[c]=l[c]);return t}t.data={attributes:{}};let e=this.index;e!==null&&(t.data.index={type:e.array.constructor.name,array:Array.prototype.slice.call(e.array)});let i=this.attributes;for(let l in i){let c=i[l];t.data.attributes[l]=c.toJSON(t.data)}let s={},r=!1;for(let l in this.morphAttributes){let c=this.morphAttributes[l],h=[];for(let u=0,d=c.length;u<d;u++){let f=c[u];h.push(f.toJSON(t.data))}h.length>0&&(s[l]=h,r=!0)}r&&(t.data.morphAttributes=s,t.data.morphTargetsRelative=this.morphTargetsRelative);let o=this.groups;o.length>0&&(t.data.groups=JSON.parse(JSON.stringify(o)));let a=this.boundingSphere;return a!==null&&(t.data.boundingSphere=a.toJSON()),t}clone(){return new this.constructor().copy(this)}copy(t){this.index=null,this.attributes={},this.morphAttributes={},this.groups=[],this.boundingBox=null,this.boundingSphere=null;let e={};this.name=t.name;let i=t.index;i!==null&&this.setIndex(i.clone());let s=t.attributes;for(let c in s){let h=s[c];this.setAttribute(c,h.clone(e))}let r=t.morphAttributes;for(let c in r){let h=[],u=r[c];for(let d=0,f=u.length;d<f;d++)h.push(u[d].clone(e));this.morphAttributes[c]=h}this.morphTargetsRelative=t.morphTargetsRelative;let o=t.groups;for(let c=0,h=o.length;c<h;c++){let u=o[c];this.addGroup(u.start,u.count,u.materialIndex)}let a=t.boundingBox;a!==null&&(this.boundingBox=a.clone());let l=t.boundingSphere;return l!==null&&(this.boundingSphere=l.clone()),this.drawRange.start=t.drawRange.start,this.drawRange.count=t.drawRange.count,this.userData=t.userData,this._transformed=t._transformed,this}dispose(){this.dispatchEvent({type:"dispose"})}};var Gc=new D,m0=new D,g0=new Qt,Wn=class{constructor(t=new D(1,0,0),e=0){this.isPlane=!0,this.normal=t,this.constant=e}set(t,e){return this.normal.copy(t),this.constant=e,this}setComponents(t,e,i,s){return this.normal.set(t,e,i),this.constant=s,this}setFromNormalAndCoplanarPoint(t,e){return this.normal.copy(t),this.constant=-e.dot(this.normal),this}setFromCoplanarPoints(t,e,i){let s=Gc.subVectors(i,e).cross(m0.subVectors(t,e)).normalize();return this.setFromNormalAndCoplanarPoint(s,t),this}copy(t){return this.normal.copy(t.normal),this.constant=t.constant,this}normalize(){let t=1/this.normal.length();return this.normal.multiplyScalar(t),this.constant*=t,this}negate(){return this.constant*=-1,this.normal.negate(),this}distanceToPoint(t){return this.normal.dot(t)+this.constant}distanceToSphere(t){return this.distanceToPoint(t.center)-t.radius}projectPoint(t,e){return e.copy(t).addScaledVector(this.normal,-this.distanceToPoint(t))}intersectLine(t,e,i=!0){let s=t.delta(Gc),r=this.normal.dot(s);if(r===0)return this.distanceToPoint(t.start)===0?e.copy(t.start):null;let o=-(t.start.dot(this.normal)+this.constant)/r;return i===!0&&(o<0||o>1)?null:e.copy(t.start).addScaledVector(s,o)}intersectsLine(t){let e=this.distanceToPoint(t.start),i=this.distanceToPoint(t.end);return e<0&&i>0||i<0&&e>0}intersectsBox(t){return t.intersectsPlane(this)}intersectsSphere(t){return t.intersectsPlane(this)}coplanarPoint(t){return t.copy(this.normal).multiplyScalar(-this.constant)}applyMatrix4(t,e){let i=e||g0.getNormalMatrix(t),s=this.coplanarPoint(Gc).applyMatrix4(t),r=this.normal.applyMatrix3(i).normalize();return this.constant=-s.dot(r),this}translate(t){return this.constant-=t.dot(this.normal),this}equals(t){return t.normal.equals(this.normal)&&t.constant===this.constant}clone(){return new this.constructor().copy(this)}toJSON(){return{normal:this.normal.toArray(),constant:this.constant}}fromJSON(t){return this.normal.fromArray(t.normal),this.constant=t.constant,this}},_0=0,Qn=class extends hi{constructor(){super(),this.isMaterial=!0,Object.defineProperty(this,"id",{value:_0++}),this.uuid=zs(),this.name="",this.type="Material",this.blending=Lr,this.side=di,this.vertexColors=!1,this.opacity=1,this.transparent=!1,this.alphaHash=!1,this.blendSrc=fh,this.blendDst=ph,this.blendEquation=Os,this.blendSrcAlpha=null,this.blendDstAlpha=null,this.blendEquationAlpha=null,this.blendColor=new Gt(0,0,0),this.blendAlpha=0,this.depthFunc=fr,this.depthTest=!0,this.depthWrite=!0,this.stencilWriteMask=255,this.stencilFunc=Yd,this.stencilRef=0,this.stencilFuncMask=255,this.stencilFail=Ca,this.stencilZFail=Ca,this.stencilZPass=Ca,this.stencilWrite=!1,this.clippingPlanes=null,this.clipIntersection=!1,this.clipShadows=!1,this.shadowSide=null,this.colorWrite=!0,this.precision=null,this.polygonOffset=!1,this.polygonOffsetFactor=0,this.polygonOffsetUnits=0,this.dithering=!1,this.alphaToCoverage=!1,this.premultipliedAlpha=!1,this.forceSinglePass=!1,this.allowOverride=!0,this.visible=!0,this.toneMapped=!0,this.userData={},this.version=0,this._alphaTest=0}get alphaTest(){return this._alphaTest}set alphaTest(t){this._alphaTest>0!=t>0&&this.version++,this._alphaTest=t}onBeforeRender(){}onBeforeCompile(){}customProgramCacheKey(){return this.onBeforeCompile.toString()}setValues(t){if(t!==void 0)for(let e in t){let i=t[e];if(i===void 0){Yt(`Material: parameter '${e}' has value of undefined.`);continue}let s=this[e];if(s===void 0){Yt(`Material: '${e}' is not a property of THREE.${this.type}.`);continue}s&&s.isColor?s.set(i):s&&s.isVector2&&i&&i.isVector2||s&&s.isEuler&&i&&i.isEuler||s&&s.isVector3&&i&&i.isVector3?s.copy(i):this[e]=i}}toJSON(t){let e=t===void 0||typeof t=="string";e&&(t={textures:{},images:{}});let i={metadata:{version:4.7,type:"Material",generator:"Material.toJSON"}};i.uuid=this.uuid,i.type=this.type,i.blending=this.blending,i.side=this.side,i.shadowSide=this.shadowSide,i.vertexColors=this.vertexColors,i.opacity=this.opacity,i.transparent=this.transparent,i.blendSrc=this.blendSrc,i.blendDst=this.blendDst,i.blendEquation=this.blendEquation,i.blendSrcAlpha=this.blendSrcAlpha,i.blendDstAlpha=this.blendDstAlpha,i.blendEquationAlpha=this.blendEquationAlpha,i.blendColor=this.blendColor.getHex(),i.blendAlpha=this.blendAlpha,i.depthFunc=this.depthFunc,i.depthTest=this.depthTest,i.depthWrite=this.depthWrite,i.colorWrite=this.colorWrite,i.clipIntersection=this.clipIntersection,i.clipShadows=this.clipShadows,i.stencilWriteMask=this.stencilWriteMask,i.stencilFunc=this.stencilFunc,i.stencilRef=this.stencilRef,i.stencilFuncMask=this.stencilFuncMask,i.stencilFail=this.stencilFail,i.stencilZFail=this.stencilZFail,i.stencilZPass=this.stencilZPass,i.stencilWrite=this.stencilWrite,i.polygonOffset=this.polygonOffset,i.polygonOffsetFactor=this.polygonOffsetFactor,i.polygonOffsetUnits=this.polygonOffsetUnits,i.dithering=this.dithering,i.alphaTest=this.alphaTest,i.alphaHash=this.alphaHash,i.alphaToCoverage=this.alphaToCoverage,i.premultipliedAlpha=this.premultipliedAlpha,i.forceSinglePass=this.forceSinglePass,i.allowOverride=this.allowOverride,i.visible=this.visible,i.toneMapped=this.toneMapped,i.name=this.name,this.color&&this.color.isColor&&(i.color=this.color.getHex()),this.roughness!==void 0&&(i.roughness=this.roughness),this.metalness!==void 0&&(i.metalness=this.metalness),this.sheen!==void 0&&(i.sheen=this.sheen),this.sheenColor&&this.sheenColor.isColor&&(i.sheenColor=this.sheenColor.getHex()),this.sheenRoughness!==void 0&&(i.sheenRoughness=this.sheenRoughness),this.emissive&&this.emissive.isColor&&(i.emissive=this.emissive.getHex()),this.emissiveIntensity!==void 0&&(i.emissiveIntensity=this.emissiveIntensity),this.specular&&this.specular.isColor&&(i.specular=this.specular.getHex()),this.specularIntensity!==void 0&&(i.specularIntensity=this.specularIntensity),this.specularColor&&this.specularColor.isColor&&(i.specularColor=this.specularColor.getHex()),this.shininess!==void 0&&(i.shininess=this.shininess),this.clearcoat!==void 0&&(i.clearcoat=this.clearcoat),this.clearcoatRoughness!==void 0&&(i.clearcoatRoughness=this.clearcoatRoughness),this.clearcoatMap&&this.clearcoatMap.isTexture&&(i.clearcoatMap=this.clearcoatMap.toJSON(t).uuid),this.clearcoatRoughnessMap&&this.clearcoatRoughnessMap.isTexture&&(i.clearcoatRoughnessMap=this.clearcoatRoughnessMap.toJSON(t).uuid),this.clearcoatNormalMap&&this.clearcoatNormalMap.isTexture&&(i.clearcoatNormalMap=this.clearcoatNormalMap.toJSON(t).uuid,i.clearcoatNormalScale=this.clearcoatNormalScale.toArray()),this.sheenColorMap&&this.sheenColorMap.isTexture&&(i.sheenColorMap=this.sheenColorMap.toJSON(t).uuid),this.sheenRoughnessMap&&this.sheenRoughnessMap.isTexture&&(i.sheenRoughnessMap=this.sheenRoughnessMap.toJSON(t).uuid),this.dispersion!==void 0&&(i.dispersion=this.dispersion),this.retroreflectivity!==void 0&&(i.retroreflectivity=this.retroreflectivity),this.iridescence!==void 0&&(i.iridescence=this.iridescence),this.iridescenceIOR!==void 0&&(i.iridescenceIOR=this.iridescenceIOR),this.iridescenceThicknessRange!==void 0&&(i.iridescenceThicknessRange=this.iridescenceThicknessRange),this.iridescenceMap&&this.iridescenceMap.isTexture&&(i.iridescenceMap=this.iridescenceMap.toJSON(t).uuid),this.iridescenceThicknessMap&&this.iridescenceThicknessMap.isTexture&&(i.iridescenceThicknessMap=this.iridescenceThicknessMap.toJSON(t).uuid),this.anisotropy!==void 0&&(i.anisotropy=this.anisotropy),this.anisotropyRotation!==void 0&&(i.anisotropyRotation=this.anisotropyRotation),this.anisotropyMap&&this.anisotropyMap.isTexture&&(i.anisotropyMap=this.anisotropyMap.toJSON(t).uuid),this.map&&this.map.isTexture&&(i.map=this.map.toJSON(t).uuid),this.matcap&&this.matcap.isTexture&&(i.matcap=this.matcap.toJSON(t).uuid),this.alphaMap&&this.alphaMap.isTexture&&(i.alphaMap=this.alphaMap.toJSON(t).uuid),this.lightMap&&this.lightMap.isTexture&&(i.lightMap=this.lightMap.toJSON(t).uuid,i.lightMapIntensity=this.lightMapIntensity),this.aoMap&&this.aoMap.isTexture&&(i.aoMap=this.aoMap.toJSON(t).uuid,i.aoMapIntensity=this.aoMapIntensity),this.bumpMap&&this.bumpMap.isTexture&&(i.bumpMap=this.bumpMap.toJSON(t).uuid,i.bumpScale=this.bumpScale),this.normalMap&&this.normalMap.isTexture&&(i.normalMap=this.normalMap.toJSON(t).uuid,i.normalMapType=this.normalMapType,i.normalScale=this.normalScale.toArray()),this.displacementMap&&this.displacementMap.isTexture&&(i.displacementMap=this.displacementMap.toJSON(t).uuid,i.displacementScale=this.displacementScale,i.displacementBias=this.displacementBias),this.roughnessMap&&this.roughnessMap.isTexture&&(i.roughnessMap=this.roughnessMap.toJSON(t).uuid),this.metalnessMap&&this.metalnessMap.isTexture&&(i.metalnessMap=this.metalnessMap.toJSON(t).uuid),this.emissiveMap&&this.emissiveMap.isTexture&&(i.emissiveMap=this.emissiveMap.toJSON(t).uuid),this.specularMap&&this.specularMap.isTexture&&(i.specularMap=this.specularMap.toJSON(t).uuid),this.specularIntensityMap&&this.specularIntensityMap.isTexture&&(i.specularIntensityMap=this.specularIntensityMap.toJSON(t).uuid),this.specularColorMap&&this.specularColorMap.isTexture&&(i.specularColorMap=this.specularColorMap.toJSON(t).uuid),this.envMap&&this.envMap.isTexture&&(i.envMap=this.envMap.toJSON(t).uuid,this.combine!==void 0&&(i.combine=this.combine)),this.envMapRotation!==void 0&&(i.envMapRotation=this.envMapRotation.toArray()),this.envMapIntensity!==void 0&&(i.envMapIntensity=this.envMapIntensity),this.reflectivity!==void 0&&(i.reflectivity=this.reflectivity),this.refractionRatio!==void 0&&(i.refractionRatio=this.refractionRatio),this.gradientMap&&this.gradientMap.isTexture&&(i.gradientMap=this.gradientMap.toJSON(t).uuid),this.transmission!==void 0&&(i.transmission=this.transmission),this.transmissionMap&&this.transmissionMap.isTexture&&(i.transmissionMap=this.transmissionMap.toJSON(t).uuid),this.thickness!==void 0&&(i.thickness=this.thickness),this.thicknessMap&&this.thicknessMap.isTexture&&(i.thicknessMap=this.thicknessMap.toJSON(t).uuid),this.attenuationDistance!==void 0&&(i.attenuationDistance=this.attenuationDistance),this.attenuationColor!==void 0&&(i.attenuationColor=this.attenuationColor.getHex()),this.size!==void 0&&(i.size=this.size),this.sizeAttenuation!==void 0&&(i.sizeAttenuation=this.sizeAttenuation),Array.isArray(this.clippingPlanes)&&this.clippingPlanes.length>0&&(i.clippingPlanes=this.clippingPlanes.map(r=>r.toJSON())),this.rotation!==void 0&&(i.rotation=this.rotation),this.depthPacking!==void 0&&(i.depthPacking=this.depthPacking),this.linewidth!==void 0&&(i.linewidth=this.linewidth),this.linecap!==void 0&&(i.linecap=this.linecap),this.linejoin!==void 0&&(i.linejoin=this.linejoin),this.dashSize!==void 0&&(i.dashSize=this.dashSize),this.gapSize!==void 0&&(i.gapSize=this.gapSize),this.scale!==void 0&&(i.scale=this.scale),this.wireframe!==void 0&&(i.wireframe=this.wireframe),this.wireframeLinewidth!==void 0&&(i.wireframeLinewidth=this.wireframeLinewidth),this.wireframeLinecap!==void 0&&(i.wireframeLinecap=this.wireframeLinecap),this.wireframeLinejoin!==void 0&&(i.wireframeLinejoin=this.wireframeLinejoin),this.flatShading!==void 0&&(i.flatShading=this.flatShading),this.fog!==void 0&&(i.fog=this.fog),Object.keys(this.userData).length>0&&(i.userData=this.userData);function s(r){let o=[];for(let a in r){let l=r[a];delete l.metadata,o.push(l)}return o}if(e){let r=s(t.textures),o=s(t.images);r.length>0&&(i.textures=r),o.length>0&&(i.images=o)}return i}fromJSON(t,e){if(t.uuid!==void 0&&(this.uuid=t.uuid),t.name!==void 0&&(this.name=t.name),t.color!==void 0&&this.color!==void 0&&this.color.setHex(t.color),t.roughness!==void 0&&(this.roughness=t.roughness),t.metalness!==void 0&&(this.metalness=t.metalness),t.sheen!==void 0&&(this.sheen=t.sheen),t.sheenColor!==void 0&&(this.sheenColor=new Gt().setHex(t.sheenColor)),t.sheenRoughness!==void 0&&(this.sheenRoughness=t.sheenRoughness),t.emissive!==void 0&&this.emissive!==void 0&&this.emissive.setHex(t.emissive),t.specular!==void 0&&this.specular!==void 0&&this.specular.setHex(t.specular),t.specularIntensity!==void 0&&(this.specularIntensity=t.specularIntensity),t.specularColor!==void 0&&this.specularColor!==void 0&&this.specularColor.setHex(t.specularColor),t.shininess!==void 0&&(this.shininess=t.shininess),t.clearcoat!==void 0&&(this.clearcoat=t.clearcoat),t.clearcoatRoughness!==void 0&&(this.clearcoatRoughness=t.clearcoatRoughness),t.dispersion!==void 0&&(this.dispersion=t.dispersion),t.retroreflectivity!==void 0&&(this.retroreflectivity=t.retroreflectivity),t.iridescence!==void 0&&(this.iridescence=t.iridescence),t.iridescenceIOR!==void 0&&(this.iridescenceIOR=t.iridescenceIOR),t.iridescenceThicknessRange!==void 0&&(this.iridescenceThicknessRange=t.iridescenceThicknessRange),t.transmission!==void 0&&(this.transmission=t.transmission),t.thickness!==void 0&&(this.thickness=t.thickness),t.attenuationDistance!==void 0&&(this.attenuationDistance=t.attenuationDistance),t.attenuationColor!==void 0&&this.attenuationColor!==void 0&&this.attenuationColor.setHex(t.attenuationColor),t.anisotropy!==void 0&&(this.anisotropy=t.anisotropy),t.anisotropyRotation!==void 0&&(this.anisotropyRotation=t.anisotropyRotation),t.fog!==void 0&&(this.fog=t.fog),t.flatShading!==void 0&&(this.flatShading=t.flatShading),t.blending!==void 0&&(this.blending=t.blending),t.combine!==void 0&&(this.combine=t.combine),t.side!==void 0&&(this.side=t.side),t.shadowSide!==void 0&&(this.shadowSide=t.shadowSide),t.opacity!==void 0&&(this.opacity=t.opacity),t.transparent!==void 0&&(this.transparent=t.transparent),t.alphaTest!==void 0&&(this.alphaTest=t.alphaTest),t.alphaHash!==void 0&&(this.alphaHash=t.alphaHash),t.depthFunc!==void 0&&(this.depthFunc=t.depthFunc),t.depthTest!==void 0&&(this.depthTest=t.depthTest),t.depthWrite!==void 0&&(this.depthWrite=t.depthWrite),t.colorWrite!==void 0&&(this.colorWrite=t.colorWrite),t.clippingPlanes!==void 0&&(this.clippingPlanes=t.clippingPlanes.map(i=>new Wn().fromJSON(i))),t.clipIntersection!==void 0&&(this.clipIntersection=t.clipIntersection),t.clipShadows!==void 0&&(this.clipShadows=t.clipShadows),t.depthPacking!==void 0&&(this.depthPacking=t.depthPacking),t.blendSrc!==void 0&&(this.blendSrc=t.blendSrc),t.blendDst!==void 0&&(this.blendDst=t.blendDst),t.blendEquation!==void 0&&(this.blendEquation=t.blendEquation),t.blendSrcAlpha!==void 0&&(this.blendSrcAlpha=t.blendSrcAlpha),t.blendDstAlpha!==void 0&&(this.blendDstAlpha=t.blendDstAlpha),t.blendEquationAlpha!==void 0&&(this.blendEquationAlpha=t.blendEquationAlpha),t.blendColor!==void 0&&this.blendColor!==void 0&&this.blendColor.setHex(t.blendColor),t.blendAlpha!==void 0&&(this.blendAlpha=t.blendAlpha),t.stencilWriteMask!==void 0&&(this.stencilWriteMask=t.stencilWriteMask),t.stencilFunc!==void 0&&(this.stencilFunc=t.stencilFunc),t.stencilRef!==void 0&&(this.stencilRef=t.stencilRef),t.stencilFuncMask!==void 0&&(this.stencilFuncMask=t.stencilFuncMask),t.stencilFail!==void 0&&(this.stencilFail=t.stencilFail),t.stencilZFail!==void 0&&(this.stencilZFail=t.stencilZFail),t.stencilZPass!==void 0&&(this.stencilZPass=t.stencilZPass),t.stencilWrite!==void 0&&(this.stencilWrite=t.stencilWrite),t.wireframe!==void 0&&(this.wireframe=t.wireframe),t.wireframeLinewidth!==void 0&&(this.wireframeLinewidth=t.wireframeLinewidth),t.wireframeLinecap!==void 0&&(this.wireframeLinecap=t.wireframeLinecap),t.wireframeLinejoin!==void 0&&(this.wireframeLinejoin=t.wireframeLinejoin),t.rotation!==void 0&&(this.rotation=t.rotation),t.linewidth!==void 0&&(this.linewidth=t.linewidth),t.linecap!==void 0&&(this.linecap=t.linecap),t.linejoin!==void 0&&(this.linejoin=t.linejoin),t.dashSize!==void 0&&(this.dashSize=t.dashSize),t.gapSize!==void 0&&(this.gapSize=t.gapSize),t.scale!==void 0&&(this.scale=t.scale),t.polygonOffset!==void 0&&(this.polygonOffset=t.polygonOffset),t.polygonOffsetFactor!==void 0&&(this.polygonOffsetFactor=t.polygonOffsetFactor),t.polygonOffsetUnits!==void 0&&(this.polygonOffsetUnits=t.polygonOffsetUnits),t.dithering!==void 0&&(this.dithering=t.dithering),t.alphaToCoverage!==void 0&&(this.alphaToCoverage=t.alphaToCoverage),t.premultipliedAlpha!==void 0&&(this.premultipliedAlpha=t.premultipliedAlpha),t.forceSinglePass!==void 0&&(this.forceSinglePass=t.forceSinglePass),t.allowOverride!==void 0&&(this.allowOverride=t.allowOverride),t.visible!==void 0&&(this.visible=t.visible),t.toneMapped!==void 0&&(this.toneMapped=t.toneMapped),t.userData!==void 0&&(this.userData=t.userData),t.vertexColors!==void 0&&(typeof t.vertexColors=="number"?this.vertexColors=t.vertexColors>0:this.vertexColors=t.vertexColors),t.size!==void 0&&(this.size=t.size),t.sizeAttenuation!==void 0&&(this.sizeAttenuation=t.sizeAttenuation),t.map!==void 0&&(this.map=e[t.map]||null),t.matcap!==void 0&&(this.matcap=e[t.matcap]||null),t.alphaMap!==void 0&&(this.alphaMap=e[t.alphaMap]||null),t.bumpMap!==void 0&&(this.bumpMap=e[t.bumpMap]||null),t.bumpScale!==void 0&&(this.bumpScale=t.bumpScale),t.normalMap!==void 0&&(this.normalMap=e[t.normalMap]||null),t.normalMapType!==void 0&&(this.normalMapType=t.normalMapType),t.normalScale!==void 0){let i=t.normalScale;Array.isArray(i)===!1&&(i=[i,i]),this.normalScale=new at().fromArray(i)}return t.displacementMap!==void 0&&(this.displacementMap=e[t.displacementMap]||null),t.displacementScale!==void 0&&(this.displacementScale=t.displacementScale),t.displacementBias!==void 0&&(this.displacementBias=t.displacementBias),t.roughnessMap!==void 0&&(this.roughnessMap=e[t.roughnessMap]||null),t.metalnessMap!==void 0&&(this.metalnessMap=e[t.metalnessMap]||null),t.emissiveMap!==void 0&&(this.emissiveMap=e[t.emissiveMap]||null),t.emissiveIntensity!==void 0&&(this.emissiveIntensity=t.emissiveIntensity),t.specularMap!==void 0&&(this.specularMap=e[t.specularMap]||null),t.specularIntensityMap!==void 0&&(this.specularIntensityMap=e[t.specularIntensityMap]||null),t.specularColorMap!==void 0&&(this.specularColorMap=e[t.specularColorMap]||null),t.envMap!==void 0&&(this.envMap=e[t.envMap]||null),t.envMapRotation!==void 0&&this.envMapRotation.fromArray(t.envMapRotation),t.envMapIntensity!==void 0&&(this.envMapIntensity=t.envMapIntensity),t.reflectivity!==void 0&&(this.reflectivity=t.reflectivity),t.refractionRatio!==void 0&&(this.refractionRatio=t.refractionRatio),t.lightMap!==void 0&&(this.lightMap=e[t.lightMap]||null),t.lightMapIntensity!==void 0&&(this.lightMapIntensity=t.lightMapIntensity),t.aoMap!==void 0&&(this.aoMap=e[t.aoMap]||null),t.aoMapIntensity!==void 0&&(this.aoMapIntensity=t.aoMapIntensity),t.gradientMap!==void 0&&(this.gradientMap=e[t.gradientMap]||null),t.clearcoatMap!==void 0&&(this.clearcoatMap=e[t.clearcoatMap]||null),t.clearcoatRoughnessMap!==void 0&&(this.clearcoatRoughnessMap=e[t.clearcoatRoughnessMap]||null),t.clearcoatNormalMap!==void 0&&(this.clearcoatNormalMap=e[t.clearcoatNormalMap]||null),t.clearcoatNormalScale!==void 0&&(this.clearcoatNormalScale=new at().fromArray(t.clearcoatNormalScale)),t.iridescenceMap!==void 0&&(this.iridescenceMap=e[t.iridescenceMap]||null),t.iridescenceThicknessMap!==void 0&&(this.iridescenceThicknessMap=e[t.iridescenceThicknessMap]||null),t.transmissionMap!==void 0&&(this.transmissionMap=e[t.transmissionMap]||null),t.thicknessMap!==void 0&&(this.thicknessMap=e[t.thicknessMap]||null),t.anisotropyMap!==void 0&&(this.anisotropyMap=e[t.anisotropyMap]||null),t.sheenColorMap!==void 0&&(this.sheenColorMap=e[t.sheenColorMap]||null),t.sheenRoughnessMap!==void 0&&(this.sheenRoughnessMap=e[t.sheenRoughnessMap]||null),this}clone(){return new this.constructor().copy(this)}copy(t){this.name=t.name,this.blending=t.blending,this.side=t.side,this.vertexColors=t.vertexColors,this.opacity=t.opacity,this.transparent=t.transparent,this.blendSrc=t.blendSrc,this.blendDst=t.blendDst,this.blendEquation=t.blendEquation,this.blendSrcAlpha=t.blendSrcAlpha,this.blendDstAlpha=t.blendDstAlpha,this.blendEquationAlpha=t.blendEquationAlpha,this.blendColor.copy(t.blendColor),this.blendAlpha=t.blendAlpha,this.depthFunc=t.depthFunc,this.depthTest=t.depthTest,this.depthWrite=t.depthWrite,this.stencilWriteMask=t.stencilWriteMask,this.stencilFunc=t.stencilFunc,this.stencilRef=t.stencilRef,this.stencilFuncMask=t.stencilFuncMask,this.stencilFail=t.stencilFail,this.stencilZFail=t.stencilZFail,this.stencilZPass=t.stencilZPass,this.stencilWrite=t.stencilWrite;let e=t.clippingPlanes,i=null;if(e!==null){let s=e.length;i=new Array(s);for(let r=0;r!==s;++r)i[r]=e[r].clone()}return this.clippingPlanes=i,this.clipIntersection=t.clipIntersection,this.clipShadows=t.clipShadows,this.shadowSide=t.shadowSide,this.colorWrite=t.colorWrite,this.precision=t.precision,this.polygonOffset=t.polygonOffset,this.polygonOffsetFactor=t.polygonOffsetFactor,this.polygonOffsetUnits=t.polygonOffsetUnits,this.dithering=t.dithering,this.alphaTest=t.alphaTest,this.alphaHash=t.alphaHash,this.alphaToCoverage=t.alphaToCoverage,this.premultipliedAlpha=t.premultipliedAlpha,this.forceSinglePass=t.forceSinglePass,this.allowOverride=t.allowOverride,this.visible=t.visible,this.toneMapped=t.toneMapped,this.userData=JSON.parse(JSON.stringify(t.userData)),this}dispose(){this.dispatchEvent({type:"dispose"})}set needsUpdate(t){t===!0&&this.version++}};var Wi=new D,Wc=new D,ua=new D,da=new D,ss=class{constructor(t=new D,e=new D(0,0,-1)){this.origin=t,this.direction=e}set(t,e){return this.origin.copy(t),this.direction.copy(e),this}copy(t){return this.origin.copy(t.origin),this.direction.copy(t.direction),this}at(t,e){return e.copy(this.origin).addScaledVector(this.direction,t)}lookAt(t){return this.direction.copy(t).sub(this.origin).normalize(),this}recast(t){return this.origin.copy(this.at(t,Wi)),this}closestPointToPoint(t,e){e.subVectors(t,this.origin);let i=e.dot(this.direction);return i<0?e.copy(this.origin):e.copy(this.origin).addScaledVector(this.direction,i)}distanceToPoint(t){return Math.sqrt(this.distanceSqToPoint(t))}distanceSqToPoint(t){let e=Wi.subVectors(t,this.origin).dot(this.direction);return e<0?this.origin.distanceToSquared(t):(Wi.copy(this.origin).addScaledVector(this.direction,e),Wi.distanceToSquared(t))}distanceSqToSegment(t,e,i,s){Wc.copy(t).add(e).multiplyScalar(.5),ua.copy(e).sub(t).normalize(),da.copy(this.origin).sub(Wc);let r=t.distanceTo(e)*.5,o=-this.direction.dot(ua),a=da.dot(this.direction),l=-da.dot(ua),c=da.lengthSq(),h=Math.abs(1-o*o),u,d,f,p;if(h>0)if(u=o*l-a,d=o*a-l,p=r*h,u>=0)if(d>=-p)if(d<=p){let _=1/h;u*=_,d*=_,f=u*(u+o*d+2*a)+d*(o*u+d+2*l)+c}else d=r,u=Math.max(0,-(o*d+a)),f=-u*u+d*(d+2*l)+c;else d=-r,u=Math.max(0,-(o*d+a)),f=-u*u+d*(d+2*l)+c;else d<=-p?(u=Math.max(0,-(-o*r+a)),d=u>0?-r:Math.min(Math.max(-r,-l),r),f=-u*u+d*(d+2*l)+c):d<=p?(u=0,d=Math.min(Math.max(-r,-l),r),f=d*(d+2*l)+c):(u=Math.max(0,-(o*r+a)),d=u>0?r:Math.min(Math.max(-r,-l),r),f=-u*u+d*(d+2*l)+c);else d=o>0?-r:r,u=Math.max(0,-(o*d+a)),f=-u*u+d*(d+2*l)+c;return i&&i.copy(this.origin).addScaledVector(this.direction,u),s&&s.copy(Wc).addScaledVector(ua,d),f}intersectSphere(t,e){if(t.radius<0)return null;Wi.subVectors(t.center,this.origin);let i=Wi.dot(this.direction),s=Wi.dot(Wi)-i*i,r=t.radius*t.radius;if(s>r)return null;let o=Math.sqrt(r-s),a=i-o,l=i+o;return l<0?null:a<0?this.at(l,e):this.at(a,e)}intersectsSphere(t){return t.radius<0?!1:this.distanceSqToPoint(t.center)<=t.radius*t.radius}distanceToPlane(t){let e=t.normal.dot(this.direction);if(e===0)return t.distanceToPoint(this.origin)===0?0:null;let i=-(this.origin.dot(t.normal)+t.constant)/e;return i>=0?i:null}intersectPlane(t,e){let i=this.distanceToPlane(t);return i===null?null:this.at(i,e)}intersectsPlane(t){let e=t.distanceToPoint(this.origin);return e===0||t.normal.dot(this.direction)*e<0}intersectBox(t,e){let i,s,r,o,a,l,c=1/this.direction.x,h=1/this.direction.y,u=1/this.direction.z,d=this.origin;return c>=0?(i=(t.min.x-d.x)*c,s=(t.max.x-d.x)*c):(i=(t.max.x-d.x)*c,s=(t.min.x-d.x)*c),h>=0?(r=(t.min.y-d.y)*h,o=(t.max.y-d.y)*h):(r=(t.max.y-d.y)*h,o=(t.min.y-d.y)*h),i>o||r>s||((r>i||isNaN(i))&&(i=r),(o<s||isNaN(s))&&(s=o),u>=0?(a=(t.min.z-d.z)*u,l=(t.max.z-d.z)*u):(a=(t.max.z-d.z)*u,l=(t.min.z-d.z)*u),i>l||a>s)||((a>i||i!==i)&&(i=a),(l<s||s!==s)&&(s=l),s<0)?null:this.at(i>=0?i:s,e)}intersectsBox(t){return this.intersectBox(t,Wi)!==null}intersectTriangle(t,e,i,s,r){let o=this.origin,a=this.direction,l=a.x,c=a.y,h=a.z,u=t.x-o.x,d=t.y-o.y,f=t.z-o.z,p=e.x-o.x,_=e.y-o.y,m=e.z-o.z,g=i.x-o.x,y=i.y-o.y,b=i.z-o.z,x=Math.abs(l),S=Math.abs(c),E=Math.abs(h),C,v,w,A,L,U,P,I,z,H,X,rt;if(x>=S&&x>=E?(w=l,U=u,z=p,rt=g,l>=0?(C=c,v=h,A=d,L=f,P=_,I=m,H=y,X=b):(C=h,v=c,A=f,L=d,P=m,I=_,H=b,X=y)):S>=E?(w=c,U=d,z=_,rt=y,c>=0?(C=h,v=l,A=f,L=u,P=m,I=p,H=b,X=g):(C=l,v=h,A=u,L=f,P=p,I=m,H=g,X=b)):(w=h,U=f,z=m,rt=b,h>=0?(C=l,v=c,A=u,L=d,P=p,I=_,H=g,X=y):(C=c,v=l,A=d,L=u,P=_,I=p,H=y,X=g)),w===0)return null;let J=C/w,tt=v/w,et=1/w,Lt=A-J*U,Ct=L-tt*U,se=P-J*z,ee=I-tt*z,re=H-J*rt,K=X-tt*rt,nt=re*ee-K*se,bt=Lt*K-Ct*re,Xt=se*Ct-ee*Lt;if(s){if(nt<0||bt<0||Xt<0)return null}else if((nt<0||bt<0||Xt<0)&&(nt>0||bt>0||Xt>0))return null;let St=nt+bt+Xt;if(St===0)return null;let qt=et*(nt*U+bt*z+Xt*rt);return(St>0?qt<0:qt>0)?null:this.at(qt/St,r)}applyMatrix4(t){return this.origin.applyMatrix4(t),this.direction.transformDirection(t),this}equals(t){return t.origin.equals(this.origin)&&t.direction.equals(this.direction)}clone(){return new this.constructor().copy(this)}},en=class extends Qn{constructor(t){super(),this.isMeshBasicMaterial=!0,this.type="MeshBasicMaterial",this.color=new Gt(16777215),this.map=null,this.lightMap=null,this.lightMapIntensity=1,this.aoMap=null,this.aoMapIntensity=1,this.specularMap=null,this.alphaMap=null,this.envMap=null,this.envMapRotation=new ui,this.combine=mh,this.reflectivity=1,this.refractionRatio=.98,this.wireframe=!1,this.wireframeLinewidth=1,this.wireframeLinecap="round",this.wireframeLinejoin="round",this.fog=!0,this.setValues(t)}copy(t){return super.copy(t),this.color.copy(t.color),this.map=t.map,this.lightMap=t.lightMap,this.lightMapIntensity=t.lightMapIntensity,this.aoMap=t.aoMap,this.aoMapIntensity=t.aoMapIntensity,this.specularMap=t.specularMap,this.alphaMap=t.alphaMap,this.envMap=t.envMap,this.envMapRotation.copy(t.envMapRotation),this.combine=t.combine,this.reflectivity=t.reflectivity,this.refractionRatio=t.refractionRatio,this.wireframe=t.wireframe,this.wireframeLinewidth=t.wireframeLinewidth,this.wireframeLinecap=t.wireframeLinecap,this.wireframeLinejoin=t.wireframeLinejoin,this.fog=t.fog,this}},Qu=new pe,Rs=new ss,fa=new Bn,td=new D,pa=new D,ma=new D,ga=new D,Xc=new D,_a=new D,ed=new D,xa=new D,Ht=class extends qe{constructor(t=new Pe,e=new en){super(),this.isMesh=!0,this.type="Mesh",this.geometry=t,this.material=e,this.morphTargetDictionary=void 0,this.morphTargetInfluences=void 0,this.count=1,this.updateMorphTargets()}copy(t,e){return super.copy(t,e),t.morphTargetInfluences!==void 0&&(this.morphTargetInfluences=t.morphTargetInfluences.slice()),t.morphTargetDictionary!==void 0&&(this.morphTargetDictionary=Object.assign({},t.morphTargetDictionary)),this.material=Array.isArray(t.material)?t.material.slice():t.material,this.geometry=t.geometry,this}updateMorphTargets(){let e=this.geometry.morphAttributes,i=Object.keys(e);if(i.length>0){let s=e[i[0]];if(s!==void 0){this.morphTargetInfluences=[],this.morphTargetDictionary={};for(let r=0,o=s.length;r<o;r++){let a=s[r].name||String(r);this.morphTargetInfluences.push(0),this.morphTargetDictionary[a]=r}}}}getVertexPosition(t,e){let i=this.geometry,s=i.attributes.position,r=i.morphAttributes.position,o=i.morphTargetsRelative;e.fromBufferAttribute(s,t);let a=this.morphTargetInfluences;if(r&&a){_a.set(0,0,0);for(let l=0,c=r.length;l<c;l++){let h=a[l],u=r[l];h!==0&&(Xc.fromBufferAttribute(u,t),o?_a.addScaledVector(Xc,h):_a.addScaledVector(Xc.sub(e),h))}e.add(_a)}return e}intersectsFrustum(t){return t.intersectsObject(this)}raycast(t,e){let i=this.geometry,s=this.material,r=this.matrixWorld;s!==void 0&&(i.boundingSphere===null&&i.computeBoundingSphere(),fa.copy(i.boundingSphere),fa.applyMatrix4(r),Rs.copy(t.ray).recast(t.near),!(fa.containsPoint(Rs.origin)===!1&&(Rs.intersectSphere(fa,td)===null||Rs.origin.distanceToSquared(td)>(t.far-t.near)**2))&&(Qu.copy(r).invert(),Rs.copy(t.ray).applyMatrix4(Qu),!(i.boundingBox!==null&&Rs.intersectsBox(i.boundingBox)===!1)&&this._computeIntersections(t,e,Rs)))}_computeIntersections(t,e,i){let s,r=this.geometry,o=this.material,a=r.index,l=r.attributes.position,c=r.attributes.uv,h=r.attributes.uv1,u=r.attributes.normal,d=r.groups,f=r.drawRange;if(a!==null)if(Array.isArray(o))for(let p=0,_=d.length;p<_;p++){let m=d[p],g=o[m.materialIndex],y=Math.max(m.start,f.start),b=Math.min(a.count,Math.min(m.start+m.count,f.start+f.count));for(let x=y,S=b;x<S;x+=3){let E=a.getX(x),C=a.getX(x+1),v=a.getX(x+2);s=ya(this,g,t,i,c,h,u,E,C,v),s&&(s.faceIndex=Math.floor(x/3),s.face.materialIndex=m.materialIndex,e.push(s))}}else{let p=Math.max(0,f.start),_=Math.min(a.count,f.start+f.count);for(let m=p,g=_;m<g;m+=3){let y=a.getX(m),b=a.getX(m+1),x=a.getX(m+2);s=ya(this,o,t,i,c,h,u,y,b,x),s&&(s.faceIndex=Math.floor(m/3),e.push(s))}}else if(l!==void 0)if(Array.isArray(o))for(let p=0,_=d.length;p<_;p++){let m=d[p],g=o[m.materialIndex],y=Math.max(m.start,f.start),b=Math.min(l.count,Math.min(m.start+m.count,f.start+f.count));for(let x=y,S=b;x<S;x+=3){let E=x,C=x+1,v=x+2;s=ya(this,g,t,i,c,h,u,E,C,v),s&&(s.faceIndex=Math.floor(x/3),s.face.materialIndex=m.materialIndex,e.push(s))}}else{let p=Math.max(0,f.start),_=Math.min(l.count,f.start+f.count);for(let m=p,g=_;m<g;m+=3){let y=m,b=m+1,x=m+2;s=ya(this,o,t,i,c,h,u,y,b,x),s&&(s.faceIndex=Math.floor(m/3),e.push(s))}}}};function x0(n,t,e,i,s,r,o,a){let l;if(t.side===Un?l=i.intersectTriangle(o,r,s,!0,a):l=i.intersectTriangle(s,r,o,t.side===di,a),l===null)return null;xa.copy(a),xa.applyMatrix4(n.matrixWorld);let c=e.ray.origin.distanceTo(xa);return c<e.near||c>e.far?null:{distance:c,point:xa.clone(),object:n}}function ya(n,t,e,i,s,r,o,a,l,c){n.getVertexPosition(a,pa),n.getVertexPosition(l,ma),n.getVertexPosition(c,ga);let h=x0(n,t,e,i,pa,ma,ga,ed);if(h){let u=new D;is.getBarycoord(ed,pa,ma,ga,u),s&&(h.uv=is.getInterpolatedAttribute(s,a,l,c,u,new at)),r&&(h.uv1=is.getInterpolatedAttribute(r,a,l,c,u,new at)),o&&(h.normal=is.getInterpolatedAttribute(o,a,l,c,u,new D),h.normal.dot(i.direction)>0&&h.normal.multiplyScalar(-1));let d={a,b:l,c,normal:new D,materialIndex:0};is.getNormal(pa,ma,ga,d.normal),h.face=d,h.barycoord=u}return h}var Is=class extends Sn{constructor(t=null,e=1,i=1,s,r,o,a,l,c=Ke,h=Ke,u,d){super(null,o,a,l,c,h,s,r,u,d),this.isDataTexture=!0,this.image={data:t,width:e,height:i},this.generateMipmaps=!1,this.flipY=!1,this.unpackAlignment=1}};var Mr=class extends un{constructor(t,e,i,s=1){super(t,e,i),this.isInstancedBufferAttribute=!0,this.meshPerAttribute=s}copy(t){return super.copy(t),this.meshPerAttribute=t.meshPerAttribute,this}toJSON(){let t=super.toJSON();return t.meshPerAttribute=this.meshPerAttribute,t.isInstancedBufferAttribute=!0,t}},or=new pe,nd=new pe,va=[],id=new dn,y0=new pe,Kr=new Ht,jr=new Bn,rs=class extends Ht{constructor(t,e,i){super(t,e),this.isInstancedMesh=!0,this.instanceMatrix=new Mr(new Float32Array(i*16),16),this.instanceColor=null,this.morphTexture=null,this.count=i,this.boundingBox=null,this.boundingSphere=null;for(let s=0;s<i;s++)this.setMatrixAt(s,y0)}computeBoundingBox(){let t=this.geometry,e=this.count;this.boundingBox===null&&(this.boundingBox=new dn),t.boundingBox===null&&t.computeBoundingBox(),this.boundingBox.makeEmpty();for(let i=0;i<e;i++)this.getMatrixAt(i,or),id.copy(t.boundingBox).applyMatrix4(or),this.boundingBox.union(id)}computeBoundingSphere(){let t=this.geometry,e=this.count;this.boundingSphere===null&&(this.boundingSphere=new Bn),t.boundingSphere===null&&t.computeBoundingSphere(),this.boundingSphere.makeEmpty();for(let i=0;i<e;i++)this.getMatrixAt(i,or),jr.copy(t.boundingSphere).applyMatrix4(or),this.boundingSphere.union(jr)}copy(t,e){return super.copy(t,e),this.instanceMatrix.copy(t.instanceMatrix),t.morphTexture!==null&&(this.morphTexture=t.morphTexture.clone()),t.instanceColor!==null&&(this.instanceColor=t.instanceColor.clone()),this.count=t.count,t.boundingBox!==null&&(this.boundingBox=t.boundingBox.clone()),t.boundingSphere!==null&&(this.boundingSphere=t.boundingSphere.clone()),this}getColorAt(t,e){return this.instanceColor===null?e.setRGB(1,1,1):e.fromArray(this.instanceColor.array,t*3)}getMatrixAt(t,e){return e.fromArray(this.instanceMatrix.array,t*16)}getMorphAt(t,e){let i=e.morphTargetInfluences,s=this.morphTexture.source.data.data,r=i.length+1,o=t*r+1;for(let a=0;a<i.length;a++)i[a]=s[o+a]}raycast(t,e){let i=this.matrixWorld,s=this.count;if(Kr.geometry=this.geometry,Kr.material=this.material,Kr.material!==void 0&&(this.boundingSphere===null&&this.computeBoundingSphere(),jr.copy(this.boundingSphere),jr.applyMatrix4(i),t.ray.intersectsSphere(jr)!==!1))for(let r=0;r<s;r++){this.getMatrixAt(r,or),nd.multiplyMatrices(i,or),Kr.matrixWorld=nd,Kr.raycast(t,va);for(let o=0,a=va.length;o<a;o++){let l=va[o];l.instanceId=r,l.object=this,e.push(l)}va.length=0}}setColorAt(t,e){return this.instanceColor===null&&(this.instanceColor=new Mr(new Float32Array(this.instanceMatrix.count*3).fill(1),3)),e.toArray(this.instanceColor.array,t*3),this}setMatrixAt(t,e){return e.toArray(this.instanceMatrix.array,t*16),this}setMorphAt(t,e){let i=e.morphTargetInfluences,s=i.length+1;this.morphTexture===null&&(this.morphTexture=new Is(new Float32Array(s*this.count),s,this.count,Nr,ti));let r=this.morphTexture.source.data.data,o=0;for(let c=0;c<i.length;c++)o+=i[c];let a=this.geometry.morphTargetsRelative?1:1-o,l=s*t;return r[l]=a,r.set(i,l+1),this}updateMorphTargets(){}dispose(){super.dispose(),this.morphTexture!==null&&(this.morphTexture.dispose(),this.morphTexture=null)}},Cs=new Bn,v0=new at(.5,.5),Ma=new D,Sr=class{constructor(t=new Wn,e=new Wn,i=new Wn,s=new Wn,r=new Wn,o=new Wn){this.planes=[t,e,i,s,r,o]}set(t,e,i,s,r,o){let a=this.planes;return a[0].copy(t),a[1].copy(e),a[2].copy(i),a[3].copy(s),a[4].copy(r),a[5].copy(o),this}copy(t){let e=this.planes;for(let i=0;i<6;i++)e[i].copy(t.planes[i]);return this}setFromProjectionMatrix(t,e=ci,i=!1){let s=this.planes,r=t.elements,o=r[0],a=r[1],l=r[2],c=r[3],h=r[4],u=r[5],d=r[6],f=r[7],p=r[8],_=r[9],m=r[10],g=r[11],y=r[12],b=r[13],x=r[14],S=r[15];if(s[0].setComponents(c-o,f-h,g-p,S-y).normalize(),s[1].setComponents(c+o,f+h,g+p,S+y).normalize(),s[2].setComponents(c+a,f+u,g+_,S+b).normalize(),s[3].setComponents(c-a,f-u,g-_,S-b).normalize(),i)s[4].setComponents(l,d,m,x).normalize(),s[5].setComponents(c-l,f-d,g-m,S-x).normalize();else if(s[4].setComponents(c-l,f-d,g-m,S-x).normalize(),e===ci)s[5].setComponents(c+l,f+d,g+m,S+x).normalize();else if(e===pr)s[5].setComponents(l,d,m,x).normalize();else throw new Error("THREE.Frustum.setFromProjectionMatrix(): Invalid coordinate system: "+e);return this}intersectsObject(t){if(t.boundingSphere!==void 0)t.boundingSphere===null&&t.computeBoundingSphere(),Cs.copy(t.boundingSphere).applyMatrix4(t.matrixWorld);else{let e=t.geometry;e.boundingSphere===null&&e.computeBoundingSphere(),Cs.copy(e.boundingSphere).applyMatrix4(t.matrixWorld)}return this.intersectsSphere(Cs)}intersectsSprite(t){Cs.center.set(0,0,0);let e=v0.distanceTo(t.center);return Cs.radius=.7071067811865476+e,Cs.applyMatrix4(t.matrixWorld),this.intersectsSphere(Cs)}intersectsSphere(t){let e=this.planes,i=t.center,s=-t.radius;for(let r=0;r<6;r++)if(e[r].distanceToPoint(i)<s)return!1;return!0}intersectsBox(t){let e=this.planes;for(let i=0;i<6;i++){let s=e[i];if(Ma.x=s.normal.x>0?t.max.x:t.min.x,Ma.y=s.normal.y>0?t.max.y:t.min.y,Ma.z=s.normal.z>0?t.max.z:t.min.z,s.distanceToPoint(Ma)<0)return!1}return!0}containsPoint(t){let e=this.planes;for(let i=0;i<6;i++)if(e[i].distanceToPoint(t)<0)return!1;return!0}clone(){return new this.constructor().copy(this)}};var br=class extends Qn{constructor(t){super(),this.isLineBasicMaterial=!0,this.type="LineBasicMaterial",this.color=new Gt(16777215),this.map=null,this.linewidth=1,this.linecap="round",this.linejoin="round",this.fog=!0,this.setValues(t)}copy(t){return super.copy(t),this.color.copy(t.color),this.map=t.map,this.linewidth=t.linewidth,this.linecap=t.linecap,this.linejoin=t.linejoin,this.fog=t.fog,this}};var Er=class extends Qn{constructor(t){super(),this.isPointsMaterial=!0,this.type="PointsMaterial",this.color=new Gt(16777215),this.map=null,this.alphaMap=null,this.size=1,this.sizeAttenuation=!0,this.fog=!0,this.setValues(t)}copy(t){return super.copy(t),this.color.copy(t.color),this.map=t.map,this.alphaMap=t.alphaMap,this.size=t.size,this.sizeAttenuation=t.sizeAttenuation,this.fog=t.fog,this}},sd=new pe,eh=new ss,Sa=new Bn,ba=new D,uo=class extends qe{constructor(t=new Pe,e=new Er){super(),this.isPoints=!0,this.type="Points",this.geometry=t,this.material=e,this.morphTargetDictionary=void 0,this.morphTargetInfluences=void 0,this.updateMorphTargets()}copy(t,e){return super.copy(t,e),this.material=Array.isArray(t.material)?t.material.slice():t.material,this.geometry=t.geometry,this}intersectsFrustum(t){return t.intersectsObject(this)}raycast(t,e){let i=this.geometry,s=this.matrixWorld,r=t.params.Points.threshold,o=i.drawRange;if(i.boundingSphere===null&&i.computeBoundingSphere(),Sa.copy(i.boundingSphere),Sa.applyMatrix4(s),Sa.radius+=r,t.ray.intersectsSphere(Sa)===!1)return;sd.copy(s).invert(),eh.copy(t.ray).applyMatrix4(sd);let a=r/((this.scale.x+this.scale.y+this.scale.z)/3),l=a*a,c=i.index,u=i.attributes.position;if(c!==null){let d=Math.max(0,o.start),f=Math.min(c.count,o.start+o.count);for(let p=d,_=f;p<_;p++){let m=c.getX(p);ba.fromBufferAttribute(u,m),rd(ba,m,l,s,t,e,this)}}else{let d=Math.max(0,o.start),f=Math.min(u.count,o.start+o.count);for(let p=d,_=f;p<_;p++)ba.fromBufferAttribute(u,p),rd(ba,p,l,s,t,e,this)}}updateMorphTargets(){let e=this.geometry.morphAttributes,i=Object.keys(e);if(i.length>0){let s=e[i[0]];if(s!==void 0){this.morphTargetInfluences=[],this.morphTargetDictionary={};for(let r=0,o=s.length;r<o;r++){let a=s[r].name||String(r);this.morphTargetInfluences.push(0),this.morphTargetDictionary[a]=r}}}}};function rd(n,t,e,i,s,r,o){let a=eh.distanceSqToPoint(n);if(a<e){let l=new D;eh.closestPointToPoint(n,l),l.applyMatrix4(i);let c=s.ray.origin.distanceTo(l);if(c<s.near||c>s.far)return;r.push({distance:c,distanceToRay:Math.sqrt(a),point:l,index:t,face:null,faceIndex:null,barycoord:null,object:o})}}var fo=class extends Sn{constructor(t=[],e=gs,i,s,r,o,a,l,c,h){super(t,e,i,s,r,o,a,l,c,h),this.isCubeTexture=!0,this.flipY=!1}get images(){return this.image}set images(t){this.image=t}},cn=class extends Sn{constructor(t,e,i,s,r,o,a,l,c){super(t,e,i,s,r,o,a,l,c),this.isCanvasTexture=!0,this.needsUpdate=!0}};var Si=class extends Sn{constructor(t,e,i=fi,s,r,o,a=Ke,l=Ke,c,h=Mi,u=1){if(h!==Mi&&h!==_s)throw new Error("THREE.DepthTexture: format must be either THREE.DepthFormat or THREE.DepthStencilFormat");let d={width:t,height:e,depth:u};super(d,s,r,o,a,l,h,i,c),this.isDepthTexture=!0,this.flipY=!1,this.generateMipmaps=!1,this.compareFunction=null}copy(t){return super.copy(t),this.source=new xr(Object.assign({},t.image)),this.compareFunction=t.compareFunction,this}toJSON(t){let e=super.toJSON(t);return e.compareFunction=this.compareFunction,e}},Wa=class extends Si{constructor(t,e=fi,i=gs,s,r,o=Ke,a=Ke,l,c=Mi){let h={width:t,height:t,depth:1},u=[h,h,h,h,h,h];super(t,t,e,i,s,r,o,a,l,c),this.image=u,this.isCubeDepthTexture=!0,this.isCubeTexture=!0}get images(){return this.image}set images(t){this.image=t}},po=class extends Sn{constructor(t=null){super(),this.sourceTexture=t,this.isExternalTexture=!0}copy(t){return super.copy(t),this.sourceTexture=t.sourceTexture,this}},bi=class n extends Pe{constructor(t=1,e=1,i=1,s=1,r=1,o=1){super(),this.type="BoxGeometry",this.parameters={width:t,height:e,depth:i,widthSegments:s,heightSegments:r,depthSegments:o};let a=this;s=Math.floor(s),r=Math.floor(r),o=Math.floor(o);let l=[],c=[],h=[],u=[],d=0,f=0;p("z","y","x",-1,-1,i,e,t,o,r,0),p("z","y","x",1,-1,i,e,-t,o,r,1),p("x","z","y",1,1,t,i,e,s,o,2),p("x","z","y",1,-1,t,i,-e,s,o,3),p("x","y","z",1,-1,t,e,i,s,r,4),p("x","y","z",-1,-1,t,e,-i,s,r,5),this.setIndex(l),this.setAttribute("position",new Kt(c,3)),this.setAttribute("normal",new Kt(h,3)),this.setAttribute("uv",new Kt(u,2));function p(_,m,g,y,b,x,S,E,C,v,w){let A=x/C,L=S/v,U=x/2,P=S/2,I=E/2,z=C+1,H=v+1,X=0,rt=0,J=new D;for(let tt=0;tt<H;tt++){let et=tt*L-P;for(let Lt=0;Lt<z;Lt++){let Ct=Lt*A-U;J[_]=Ct*y,J[m]=et*b,J[g]=I,c.push(J.x,J.y,J.z),J[_]=0,J[m]=0,J[g]=E>0?1:-1,h.push(J.x,J.y,J.z),u.push(Lt/C),u.push(1-tt/v),X+=1}}for(let tt=0;tt<v;tt++)for(let et=0;et<C;et++){let Lt=d+et+z*tt,Ct=d+et+z*(tt+1),se=d+(et+1)+z*(tt+1),ee=d+(et+1)+z*tt;l.push(Lt,Ct,ee),l.push(Ct,se,ee),rt+=6}a.addGroup(f,rt,w),f+=rt,d+=X}}copy(t){return super.copy(t),this.parameters=Object.assign({},t.parameters),this}static fromJSON(t){return new n(t.width,t.height,t.depth,t.widthSegments,t.heightSegments,t.depthSegments)}};var Ls=class n extends Pe{constructor(t=1,e=32,i=0,s=Math.PI*2){super(),this.type="CircleGeometry",this.parameters={radius:t,segments:e,thetaStart:i,thetaLength:s},e=Math.max(3,e);let r=[],o=[],a=[],l=[],c=new D,h=new at;o.push(0,0,0),a.push(0,0,1),l.push(.5,.5);for(let u=0,d=3;u<=e;u++,d+=3){let f=i+u/e*s;c.x=t*Math.cos(f),c.y=t*Math.sin(f),o.push(c.x,c.y,c.z),a.push(0,0,1),h.x=(o[d]/t+1)/2,h.y=(o[d+1]/t+1)/2,l.push(h.x,h.y)}for(let u=1;u<=e;u++)r.push(u,u+1,0);this.setIndex(r),this.setAttribute("position",new Kt(o,3)),this.setAttribute("normal",new Kt(a,3)),this.setAttribute("uv",new Kt(l,2))}copy(t){return super.copy(t),this.parameters=Object.assign({},t.parameters),this}static fromJSON(t){return new n(t.radius,t.segments,t.thetaStart,t.thetaLength)}},Ei=class n extends Pe{constructor(t=1,e=1,i=1,s=32,r=1,o=!1,a=0,l=Math.PI*2){super(),this.type="CylinderGeometry",this.parameters={radiusTop:t,radiusBottom:e,height:i,radialSegments:s,heightSegments:r,openEnded:o,thetaStart:a,thetaLength:l};let c=this;s=Math.floor(s),r=Math.floor(r);let h=[],u=[],d=[],f=[],p=0,_=[],m=i/2,g=0;y(),o===!1&&(t>0&&b(!0),e>0&&b(!1)),this.setIndex(h),this.setAttribute("position",new Kt(u,3)),this.setAttribute("normal",new Kt(d,3)),this.setAttribute("uv",new Kt(f,2));function y(){let x=new D,S=new D,E=0,C=(e-t)/i;for(let v=0;v<=r;v++){let w=[],A=v/r,L=A*(e-t)+t;for(let U=0;U<=s;U++){let P=U/s,I=P*l+a,z=Math.sin(I),H=Math.cos(I);S.x=L*z,S.y=-A*i+m,S.z=L*H,u.push(S.x,S.y,S.z),x.set(z,C,H).normalize(),d.push(x.x,x.y,x.z),f.push(P,1-A),w.push(p++)}_.push(w)}for(let v=0;v<s;v++)for(let w=0;w<r;w++){let A=_[w][v],L=_[w+1][v],U=_[w+1][v+1],P=_[w][v+1];(t>0||w!==0)&&(h.push(A,L,P),E+=3),(e>0||w!==r-1)&&(h.push(L,U,P),E+=3)}c.addGroup(g,E,0),g+=E}function b(x){let S=p,E=new at,C=new D,v=0,w=x===!0?t:e,A=x===!0?1:-1;for(let U=1;U<=s;U++)u.push(0,m*A,0),d.push(0,A,0),f.push(.5,.5),p++;let L=p;for(let U=0;U<=s;U++){let I=U/s*l+a,z=Math.cos(I),H=Math.sin(I);C.x=w*H,C.y=m*A,C.z=w*z,u.push(C.x,C.y,C.z),d.push(0,A,0),E.x=z*.5+.5,E.y=H*.5*A+.5,f.push(E.x,E.y),p++}for(let U=0;U<s;U++){let P=S+U,I=L+U;x===!0?h.push(I,I+1,P):h.push(I+1,I,P),v+=3}c.addGroup(g,v,x===!0?1:2),g+=v}}copy(t){return super.copy(t),this.parameters=Object.assign({},t.parameters),this}static fromJSON(t){return new n(t.radiusTop,t.radiusBottom,t.height,t.radialSegments,t.heightSegments,t.openEnded,t.thetaStart,t.thetaLength)}},mo=class n extends Ei{constructor(t=1,e=1,i=32,s=1,r=!1,o=0,a=Math.PI*2){super(0,t,e,i,s,r,o,a),this.type="ConeGeometry",this.parameters={radius:t,height:e,radialSegments:i,heightSegments:s,openEnded:r,thetaStart:o,thetaLength:a}}static fromJSON(t){return new n(t.radius,t.height,t.radialSegments,t.heightSegments,t.openEnded,t.thetaStart,t.thetaLength)}},Xa=class n extends Pe{constructor(t=[],e=[],i=1,s=0){super(),this.type="PolyhedronGeometry",this.parameters={vertices:t,indices:e,radius:i,detail:s};let r=[],o=[];a(s),c(i),h(),this.setAttribute("position",new Kt(r,3)),this.setAttribute("normal",new Kt(r.slice(),3)),this.setAttribute("uv",new Kt(o,2)),s===0?this.computeVertexNormals():this.normalizeNormals();function a(y){let b=new D,x=new D,S=new D;for(let E=0;E<e.length;E+=3)f(e[E+0],b),f(e[E+1],x),f(e[E+2],S),l(b,x,S,y)}function l(y,b,x,S){let E=S+1,C=[];for(let v=0;v<=E;v++){C[v]=[];let w=y.clone().lerp(x,v/E),A=b.clone().lerp(x,v/E),L=E-v;for(let U=0;U<=L;U++)U===0&&v===E?C[v][U]=w:C[v][U]=w.clone().lerp(A,U/L)}for(let v=0;v<E;v++)for(let w=0;w<2*(E-v)-1;w++){let A=Math.floor(w/2);w%2===0?(d(C[v][A+1]),d(C[v+1][A]),d(C[v][A])):(d(C[v][A+1]),d(C[v+1][A+1]),d(C[v+1][A]))}}function c(y){let b=new D;for(let x=0;x<r.length;x+=3)b.x=r[x+0],b.y=r[x+1],b.z=r[x+2],b.normalize().multiplyScalar(y),r[x+0]=b.x,r[x+1]=b.y,r[x+2]=b.z}function h(){let y=new D;for(let b=0;b<r.length;b+=3){y.x=r[b+0],y.y=r[b+1],y.z=r[b+2];let x=m(y)/2/Math.PI+.5,S=g(y)/Math.PI+.5;o.push(x,1-S)}p(),u()}function u(){for(let y=0;y<o.length;y+=6){let b=o[y+0],x=o[y+2],S=o[y+4],E=Math.max(b,x,S),C=Math.min(b,x,S);E>.9&&C<.1&&(b<.2&&(o[y+0]+=1),x<.2&&(o[y+2]+=1),S<.2&&(o[y+4]+=1))}}function d(y){r.push(y.x,y.y,y.z)}function f(y,b){let x=y*3;b.x=t[x+0],b.y=t[x+1],b.z=t[x+2]}function p(){let y=new D,b=new D,x=new D,S=new D,E=new at,C=new at,v=new at;for(let w=0,A=0;w<r.length;w+=9,A+=6){y.set(r[w+0],r[w+1],r[w+2]),b.set(r[w+3],r[w+4],r[w+5]),x.set(r[w+6],r[w+7],r[w+8]),E.set(o[A+0],o[A+1]),C.set(o[A+2],o[A+3]),v.set(o[A+4],o[A+5]),S.copy(y).add(b).add(x).divideScalar(3);let L=m(S);_(E,A+0,y,L),_(C,A+2,b,L),_(v,A+4,x,L)}}function _(y,b,x,S){S<0&&y.x===1&&(o[b]=y.x-1),x.x===0&&x.z===0&&(o[b]=S/2/Math.PI+.5)}function m(y){return Math.atan2(y.z,-y.x)}function g(y){return Math.atan2(-y.y,Math.sqrt(y.x*y.x+y.z*y.z))}}copy(t){return super.copy(t),this.parameters=Object.assign({},t.parameters),this}static fromJSON(t){return new n(t.vertices,t.indices,t.radius,t.detail)}};var Xn=class{constructor(){this.type="Curve",this.arcLengthDivisions=200,this.needsUpdate=!1,this.cacheArcLengths=null}getPoint(){Yt("Curve: .getPoint() not implemented.")}getPointAt(t,e){let i=this.getUtoTmapping(t);return this.getPoint(i,e)}getPoints(t=5){let e=[];for(let i=0;i<=t;i++)e.push(this.getPoint(i/t));return e}getSpacedPoints(t=5){let e=[];for(let i=0;i<=t;i++)e.push(this.getPointAt(i/t));return e}getLength(){let t=this.getLengths();return t[t.length-1]}getLengths(t=this.arcLengthDivisions){if(this.cacheArcLengths&&this.cacheArcLengths.length===t+1&&!this.needsUpdate)return this.cacheArcLengths;this.needsUpdate=!1;let e=[],i,s=this.getPoint(0),r=0;e.push(0);for(let o=1;o<=t;o++)i=this.getPoint(o/t),r+=i.distanceTo(s),e.push(r),s=i;return this.cacheArcLengths=e,e}updateArcLengths(){this.needsUpdate=!0,this.getLengths()}getUtoTmapping(t,e=null){let i=this.getLengths(),s=0,r=i.length,o;e?o=e:o=t*i[r-1];let a=0,l=r-1,c;for(;a<=l;)if(s=Math.floor(a+(l-a)/2),c=i[s]-o,c<0)a=s+1;else if(c>0)l=s-1;else{l=s;break}if(s=l,i[s]===o)return s/(r-1);let h=i[s],d=i[s+1]-h,f=(o-h)/d;return(s+f)/(r-1)}getTangent(t,e){let s=t-1e-4,r=t+1e-4;s<0&&(s=0),r>1&&(r=1);let o=this.getPoint(s),a=this.getPoint(r),l=e||(o.isVector2?new at:new D);return l.copy(a).sub(o).normalize(),l}getTangentAt(t,e){let i=this.getUtoTmapping(t);return this.getTangent(i,e)}computeFrenetFrames(t,e=!1){let i=new D,s=[],r=[],o=[],a=new D,l=new pe;for(let f=0;f<=t;f++){let p=f/t;s[f]=this.getTangentAt(p,new D)}r[0]=new D,o[0]=new D;let c=Number.MAX_VALUE,h=Math.abs(s[0].x),u=Math.abs(s[0].y),d=Math.abs(s[0].z);h<=c&&(c=h,i.set(1,0,0)),u<=c&&(c=u,i.set(0,1,0)),d<=c&&i.set(0,0,1),a.crossVectors(s[0],i).normalize(),r[0].crossVectors(s[0],a),o[0].crossVectors(s[0],r[0]);for(let f=1;f<=t;f++){if(r[f]=r[f-1].clone(),o[f]=o[f-1].clone(),a.crossVectors(s[f-1],s[f]),a.length()>Number.EPSILON){a.normalize();let p=Math.acos(ne(s[f-1].dot(s[f]),-1,1));r[f].applyMatrix4(l.makeRotationAxis(a,p))}o[f].crossVectors(s[f],r[f])}if(e===!0){let f=Math.acos(ne(r[0].dot(r[t]),-1,1));f/=t,s[0].dot(a.crossVectors(r[0],r[t]))>0&&(f=-f);for(let p=1;p<=t;p++)r[p].applyMatrix4(l.makeRotationAxis(s[p],f*p)),o[p].crossVectors(s[p],r[p])}return{tangents:s,normals:r,binormals:o}}clone(){return new this.constructor().copy(this)}copy(t){return this.arcLengthDivisions=t.arcLengthDivisions,this}toJSON(){let t={metadata:{version:4.7,type:"Curve",generator:"Curve.toJSON"}};return t.arcLengthDivisions=this.arcLengthDivisions,t.type=this.type,t}fromJSON(t){return this.arcLengthDivisions=t.arcLengthDivisions,this}},Tr=class extends Xn{constructor(t=0,e=0,i=1,s=1,r=0,o=Math.PI*2,a=!1,l=0){super(),this.isEllipseCurve=!0,this.type="EllipseCurve",this.aX=t,this.aY=e,this.xRadius=i,this.yRadius=s,this.aStartAngle=r,this.aEndAngle=o,this.aClockwise=a,this.aRotation=l}getPoint(t,e=new at){let i=e,s=Math.PI*2,r=this.aEndAngle-this.aStartAngle,o=Math.abs(r)<Number.EPSILON;for(;r<0;)r+=s;for(;r>s;)r-=s;r<Number.EPSILON&&(o?r=0:r=s),this.aClockwise===!0&&!o&&(r===s?r=-s:r=r-s);let a=this.aStartAngle+t*r,l=this.aX+this.xRadius*Math.cos(a),c=this.aY+this.yRadius*Math.sin(a);if(this.aRotation!==0){let h=Math.cos(this.aRotation),u=Math.sin(this.aRotation),d=l-this.aX,f=c-this.aY;l=d*h-f*u+this.aX,c=d*u+f*h+this.aY}return i.set(l,c)}copy(t){return super.copy(t),this.aX=t.aX,this.aY=t.aY,this.xRadius=t.xRadius,this.yRadius=t.yRadius,this.aStartAngle=t.aStartAngle,this.aEndAngle=t.aEndAngle,this.aClockwise=t.aClockwise,this.aRotation=t.aRotation,this}toJSON(){let t=super.toJSON();return t.aX=this.aX,t.aY=this.aY,t.xRadius=this.xRadius,t.yRadius=this.yRadius,t.aStartAngle=this.aStartAngle,t.aEndAngle=this.aEndAngle,t.aClockwise=this.aClockwise,t.aRotation=this.aRotation,t}fromJSON(t){return super.fromJSON(t),this.aX=t.aX,this.aY=t.aY,this.xRadius=t.xRadius,this.yRadius=t.yRadius,this.aStartAngle=t.aStartAngle,this.aEndAngle=t.aEndAngle,this.aClockwise=t.aClockwise,this.aRotation=t.aRotation,this}},qa=class extends Tr{constructor(t,e,i,s,r,o){super(t,e,i,i,s,r,o),this.isArcCurve=!0,this.type="ArcCurve"}};function Dh(){let n=0,t=0,e=0,i=0;function s(r,o,a,l){n=r,t=a,e=-3*r+3*o-2*a-l,i=2*r-2*o+a+l}return{initCatmullRom:function(r,o,a,l,c){s(o,a,c*(a-r),c*(l-o))},initNonuniformCatmullRom:function(r,o,a,l,c,h,u){let d=(o-r)/c-(a-r)/(c+h)+(a-o)/h,f=(a-o)/h-(l-o)/(h+u)+(l-a)/u;d*=h,f*=h,s(o,a,d,f)},calc:function(r){let o=r*r,a=o*r;return n+t*r+e*o+i*a}}}var od=new D,ad=new D,qc=new Dh,Yc=new Dh,Zc=new Dh,wr=class extends Xn{constructor(t=[],e=!1,i="centripetal",s=.5){super(),this.isCatmullRomCurve3=!0,this.type="CatmullRomCurve3",this.points=t,this.closed=e,this.curveType=i,this.tension=s}getPoint(t,e=new D){let i=e,s=this.points,r=s.length,o=(r-(this.closed?0:1))*t,a=Math.floor(o),l=o-a;this.closed?a+=a>0?0:(Math.floor(Math.abs(a)/r)+1)*r:l===0&&a===r-1&&(a=r-2,l=1);let c,h;this.closed||a>0?c=s[(a-1)%r]:(ad.subVectors(s[0],s[1]).add(s[0]),c=ad);let u=s[a%r],d=s[(a+1)%r];if(this.closed||a+2<r?h=s[(a+2)%r]:(od.subVectors(s[r-1],s[r-2]).add(s[r-1]),h=od),this.curveType==="centripetal"||this.curveType==="chordal"){let f=this.curveType==="chordal"?.5:.25,p=Math.pow(c.distanceToSquared(u),f),_=Math.pow(u.distanceToSquared(d),f),m=Math.pow(d.distanceToSquared(h),f);_<1e-4&&(_=1),p<1e-4&&(p=_),m<1e-4&&(m=_),qc.initNonuniformCatmullRom(c.x,u.x,d.x,h.x,p,_,m),Yc.initNonuniformCatmullRom(c.y,u.y,d.y,h.y,p,_,m),Zc.initNonuniformCatmullRom(c.z,u.z,d.z,h.z,p,_,m)}else this.curveType==="catmullrom"&&(qc.initCatmullRom(c.x,u.x,d.x,h.x,this.tension),Yc.initCatmullRom(c.y,u.y,d.y,h.y,this.tension),Zc.initCatmullRom(c.z,u.z,d.z,h.z,this.tension));return i.set(qc.calc(l),Yc.calc(l),Zc.calc(l)),i}copy(t){super.copy(t),this.points=[];for(let e=0,i=t.points.length;e<i;e++){let s=t.points[e];this.points.push(s.clone())}return this.closed=t.closed,this.curveType=t.curveType,this.tension=t.tension,this}toJSON(){let t=super.toJSON();t.points=[];for(let e=0,i=this.points.length;e<i;e++){let s=this.points[e];t.points.push(s.toArray())}return t.closed=this.closed,t.curveType=this.curveType,t.tension=this.tension,t}fromJSON(t){super.fromJSON(t),this.points=[];for(let e=0,i=t.points.length;e<i;e++){let s=t.points[e];this.points.push(new D().fromArray(s))}return this.closed=t.closed,this.curveType=t.curveType,this.tension=t.tension,this}};function ld(n,t,e,i,s){let r=(i-t)*.5,o=(s-e)*.5,a=n*n,l=n*a;return(2*e-2*i+r+o)*l+(-3*e+3*i-2*r-o)*a+r*n+e}function M0(n,t){let e=1-n;return e*e*t}function S0(n,t){return 2*(1-n)*n*t}function b0(n,t){return n*n*t}function no(n,t,e,i){return M0(n,t)+S0(n,e)+b0(n,i)}function E0(n,t){let e=1-n;return e*e*e*t}function T0(n,t){let e=1-n;return 3*e*e*n*t}function w0(n,t){return 3*(1-n)*n*n*t}function A0(n,t){return n*n*n*t}function io(n,t,e,i,s){return E0(n,t)+T0(n,e)+w0(n,i)+A0(n,s)}var go=class extends Xn{constructor(t=new at,e=new at,i=new at,s=new at){super(),this.isCubicBezierCurve=!0,this.type="CubicBezierCurve",this.v0=t,this.v1=e,this.v2=i,this.v3=s}getPoint(t,e=new at){let i=e,s=this.v0,r=this.v1,o=this.v2,a=this.v3;return i.set(io(t,s.x,r.x,o.x,a.x),io(t,s.y,r.y,o.y,a.y)),i}copy(t){return super.copy(t),this.v0.copy(t.v0),this.v1.copy(t.v1),this.v2.copy(t.v2),this.v3.copy(t.v3),this}toJSON(){let t=super.toJSON();return t.v0=this.v0.toArray(),t.v1=this.v1.toArray(),t.v2=this.v2.toArray(),t.v3=this.v3.toArray(),t}fromJSON(t){return super.fromJSON(t),this.v0.fromArray(t.v0),this.v1.fromArray(t.v1),this.v2.fromArray(t.v2),this.v3.fromArray(t.v3),this}},Ya=class extends Xn{constructor(t=new D,e=new D,i=new D,s=new D){super(),this.isCubicBezierCurve3=!0,this.type="CubicBezierCurve3",this.v0=t,this.v1=e,this.v2=i,this.v3=s}getPoint(t,e=new D){let i=e,s=this.v0,r=this.v1,o=this.v2,a=this.v3;return i.set(io(t,s.x,r.x,o.x,a.x),io(t,s.y,r.y,o.y,a.y),io(t,s.z,r.z,o.z,a.z)),i}copy(t){return super.copy(t),this.v0.copy(t.v0),this.v1.copy(t.v1),this.v2.copy(t.v2),this.v3.copy(t.v3),this}toJSON(){let t=super.toJSON();return t.v0=this.v0.toArray(),t.v1=this.v1.toArray(),t.v2=this.v2.toArray(),t.v3=this.v3.toArray(),t}fromJSON(t){return super.fromJSON(t),this.v0.fromArray(t.v0),this.v1.fromArray(t.v1),this.v2.fromArray(t.v2),this.v3.fromArray(t.v3),this}},_o=class extends Xn{constructor(t=new at,e=new at){super(),this.isLineCurve=!0,this.type="LineCurve",this.v1=t,this.v2=e}getPoint(t,e=new at){let i=e;return t===1?i.copy(this.v2):(i.copy(this.v2).sub(this.v1),i.multiplyScalar(t).add(this.v1)),i}getPointAt(t,e){return this.getPoint(t,e)}getTangent(t,e=new at){return e.subVectors(this.v2,this.v1).normalize()}getTangentAt(t,e){return this.getTangent(t,e)}copy(t){return super.copy(t),this.v1.copy(t.v1),this.v2.copy(t.v2),this}toJSON(){let t=super.toJSON();return t.v1=this.v1.toArray(),t.v2=this.v2.toArray(),t}fromJSON(t){return super.fromJSON(t),this.v1.fromArray(t.v1),this.v2.fromArray(t.v2),this}},Za=class extends Xn{constructor(t=new D,e=new D){super(),this.isLineCurve3=!0,this.type="LineCurve3",this.v1=t,this.v2=e}getPoint(t,e=new D){let i=e;return t===1?i.copy(this.v2):(i.copy(this.v2).sub(this.v1),i.multiplyScalar(t).add(this.v1)),i}getPointAt(t,e){return this.getPoint(t,e)}getTangent(t,e=new D){return e.subVectors(this.v2,this.v1).normalize()}getTangentAt(t,e){return this.getTangent(t,e)}copy(t){return super.copy(t),this.v1.copy(t.v1),this.v2.copy(t.v2),this}toJSON(){let t=super.toJSON();return t.v1=this.v1.toArray(),t.v2=this.v2.toArray(),t}fromJSON(t){return super.fromJSON(t),this.v1.fromArray(t.v1),this.v2.fromArray(t.v2),this}},xo=class extends Xn{constructor(t=new at,e=new at,i=new at){super(),this.isQuadraticBezierCurve=!0,this.type="QuadraticBezierCurve",this.v0=t,this.v1=e,this.v2=i}getPoint(t,e=new at){let i=e,s=this.v0,r=this.v1,o=this.v2;return i.set(no(t,s.x,r.x,o.x),no(t,s.y,r.y,o.y)),i}copy(t){return super.copy(t),this.v0.copy(t.v0),this.v1.copy(t.v1),this.v2.copy(t.v2),this}toJSON(){let t=super.toJSON();return t.v0=this.v0.toArray(),t.v1=this.v1.toArray(),t.v2=this.v2.toArray(),t}fromJSON(t){return super.fromJSON(t),this.v0.fromArray(t.v0),this.v1.fromArray(t.v1),this.v2.fromArray(t.v2),this}},yo=class extends Xn{constructor(t=new D,e=new D,i=new D){super(),this.isQuadraticBezierCurve3=!0,this.type="QuadraticBezierCurve3",this.v0=t,this.v1=e,this.v2=i}getPoint(t,e=new D){let i=e,s=this.v0,r=this.v1,o=this.v2;return i.set(no(t,s.x,r.x,o.x),no(t,s.y,r.y,o.y),no(t,s.z,r.z,o.z)),i}copy(t){return super.copy(t),this.v0.copy(t.v0),this.v1.copy(t.v1),this.v2.copy(t.v2),this}toJSON(){let t=super.toJSON();return t.v0=this.v0.toArray(),t.v1=this.v1.toArray(),t.v2=this.v2.toArray(),t}fromJSON(t){return super.fromJSON(t),this.v0.fromArray(t.v0),this.v1.fromArray(t.v1),this.v2.fromArray(t.v2),this}},vo=class extends Xn{constructor(t=[]){super(),this.isSplineCurve=!0,this.type="SplineCurve",this.points=t}getPoint(t,e=new at){let i=e,s=this.points,r=(s.length-1)*t,o=Math.floor(r),a=r-o,l=s[o===0?o:o-1],c=s[o],h=s[o>s.length-2?s.length-1:o+1],u=s[o>s.length-3?s.length-1:o+2];return i.set(ld(a,l.x,c.x,h.x,u.x),ld(a,l.y,c.y,h.y,u.y)),i}copy(t){super.copy(t),this.points=[];for(let e=0,i=t.points.length;e<i;e++){let s=t.points[e];this.points.push(s.clone())}return this}toJSON(){let t=super.toJSON();t.points=[];for(let e=0,i=this.points.length;e<i;e++){let s=this.points[e];t.points.push(s.toArray())}return t}fromJSON(t){super.fromJSON(t),this.points=[];for(let e=0,i=t.points.length;e<i;e++){let s=t.points[e];this.points.push(new at().fromArray(s))}return this}},Ja=Object.freeze({__proto__:null,ArcCurve:qa,CatmullRomCurve3:wr,CubicBezierCurve:go,CubicBezierCurve3:Ya,EllipseCurve:Tr,LineCurve:_o,LineCurve3:Za,QuadraticBezierCurve:xo,QuadraticBezierCurve3:yo,SplineCurve:vo}),$a=class extends Xn{constructor(){super(),this.type="CurvePath",this.curves=[],this.autoClose=!1}add(t){this.curves.push(t)}closePath(){let t=this.curves[0].getPoint(0),e=this.curves[this.curves.length-1].getPoint(1);if(!t.equals(e)){let i=t.isVector2===!0?"LineCurve":"LineCurve3";this.curves.push(new Ja[i](e,t))}return this}getPoint(t,e){let i=t*this.getLength(),s=this.getCurveLengths(),r=0;for(;r<s.length;){if(s[r]>=i){let o=s[r]-i,a=this.curves[r],l=a.getLength(),c=l===0?0:1-o/l;return a.getPointAt(c,e)}r++}return null}getLength(){let t=this.getCurveLengths();return t[t.length-1]}updateArcLengths(){this.needsUpdate=!0,this.cacheLengths=null,this.getCurveLengths()}getCurveLengths(){if(this.cacheLengths&&this.cacheLengths.length===this.curves.length)return this.cacheLengths;let t=[],e=0;for(let i=0,s=this.curves.length;i<s;i++)e+=this.curves[i].getLength(),t.push(e);return this.cacheLengths=t,t}getSpacedPoints(t=40){let e=[];for(let i=0;i<=t;i++)e.push(this.getPoint(i/t));return this.autoClose&&e.push(e[0]),e}getPoints(t=12){let e=[],i;for(let s=0,r=this.curves;s<r.length;s++){let o=r[s],a=o.isEllipseCurve?t*2:o.isLineCurve||o.isLineCurve3?1:o.isSplineCurve?t*o.points.length:t,l=o.getPoints(a);for(let c=0;c<l.length;c++){let h=l[c];i&&i.equals(h)||(e.push(h),i=h)}}return this.autoClose&&e.length>1&&!e[e.length-1].equals(e[0])&&e.push(e[0]),e}copy(t){super.copy(t),this.curves=[];for(let e=0,i=t.curves.length;e<i;e++){let s=t.curves[e];this.curves.push(s.clone())}return this.autoClose=t.autoClose,this}toJSON(){let t=super.toJSON();t.autoClose=this.autoClose,t.curves=[];for(let e=0,i=this.curves.length;e<i;e++){let s=this.curves[e];t.curves.push(s.toJSON())}return t}fromJSON(t){super.fromJSON(t),this.autoClose=t.autoClose,this.curves=[];for(let e=0,i=t.curves.length;e<i;e++){let s=t.curves[e];this.curves.push(new Ja[s.type]().fromJSON(s))}return this}},jt=class extends $a{constructor(t){super(),this.type="Path",this.currentPoint=new at,t&&this.setFromPoints(t)}setFromPoints(t){this.moveTo(t[0].x,t[0].y);for(let e=1,i=t.length;e<i;e++)this.lineTo(t[e].x,t[e].y);return this}moveTo(t,e){return this.currentPoint.set(t,e),this}lineTo(t,e){let i=new _o(this.currentPoint.clone(),new at(t,e));return this.curves.push(i),this.currentPoint.set(t,e),this}quadraticCurveTo(t,e,i,s){let r=new xo(this.currentPoint.clone(),new at(t,e),new at(i,s));return this.curves.push(r),this.currentPoint.set(i,s),this}bezierCurveTo(t,e,i,s,r,o){let a=new go(this.currentPoint.clone(),new at(t,e),new at(i,s),new at(r,o));return this.curves.push(a),this.currentPoint.set(r,o),this}splineThru(t){let e=[this.currentPoint.clone()].concat(t),i=new vo(e);return this.curves.push(i),this.currentPoint.copy(t[t.length-1]),this}arc(t,e,i,s,r,o){let a=this.currentPoint.x,l=this.currentPoint.y;return this.absarc(t+a,e+l,i,s,r,o),this}absarc(t,e,i,s,r,o){return this.absellipse(t,e,i,i,s,r,o),this}ellipse(t,e,i,s,r,o,a,l){let c=this.currentPoint.x,h=this.currentPoint.y;return this.absellipse(t+c,e+h,i,s,r,o,a,l),this}absellipse(t,e,i,s,r,o,a,l){let c=new Tr(t,e,i,s,r,o,a,l);if(this.curves.length>0){let u=c.getPoint(0);u.equals(this.currentPoint)||this.lineTo(u.x,u.y)}this.curves.push(c);let h=c.getPoint(1);return this.currentPoint.copy(h),this}copy(t){return super.copy(t),this.currentPoint.copy(t.currentPoint),this}toJSON(){let t=super.toJSON();return t.currentPoint=this.currentPoint.toArray(),t}fromJSON(t){return super.fromJSON(t),this.currentPoint.fromArray(t.currentPoint),this}},Ve=class extends jt{constructor(t){super(t),this.uuid=zs(),this.type="Shape",this.holes=[]}getPointsHoles(t){let e=[];for(let i=0,s=this.holes.length;i<s;i++)e[i]=this.holes[i].getPoints(t);return e}extractPoints(t){return{shape:this.getPoints(t),holes:this.getPointsHoles(t)}}copy(t){super.copy(t),this.holes=[];for(let e=0,i=t.holes.length;e<i;e++){let s=t.holes[e];this.holes.push(s.clone())}return this}toJSON(){let t=super.toJSON();t.uuid=this.uuid,t.holes=[];for(let e=0,i=this.holes.length;e<i;e++){let s=this.holes[e];t.holes.push(s.toJSON())}return t}fromJSON(t){super.fromJSON(t),this.uuid=t.uuid,this.holes=[];for(let e=0,i=t.holes.length;e<i;e++){let s=t.holes[e];this.holes.push(new jt().fromJSON(s))}return this}};function R0(n,t,e=2){let i=t&&t.length,s=i?t[0]*e:n.length,r=af(n,0,s,e,!0),o=[];if(!r||r.next===r.prev)return o;let a,l,c;if(i&&(r=D0(n,t,r,e)),n.length>80*e){a=n[0],l=n[1];let h=a,u=l;for(let d=e;d<s;d+=e){let f=n[d],p=n[d+1];f<a&&(a=f),p<l&&(l=p),f>h&&(h=f),p>u&&(u=p)}c=Math.max(h-a,u-l),c=c!==0?32767/c:0}return Mo(r,o,e,a,l,c,0),o}function af(n,t,e,i,s){let r;if(s===W0(n,t,e,i)>0)for(let o=t;o<e;o+=i)r=cd(o/i|0,n[o],n[o+1],r);else for(let o=e-i;o>=t;o-=i)r=cd(o/i|0,n[o],n[o+1],r);return r&&Ar(r,r.next)&&(bo(r),r=r.next),r}function Ds(n,t){if(!n)return n;t||(t=n);let e=n,i;do if(i=!1,!e.steiner&&(Ar(e,e.next)||ze(e.prev,e,e.next)===0)){if(bo(e),e=t=e.prev,e===e.next)break;i=!0}else e=e.next;while(i||e!==t);return t}function Mo(n,t,e,i,s,r,o){if(!n)return;!o&&r&&B0(n,i,s,r);let a=n;for(;n.prev!==n.next;){let l=n.prev,c=n.next;if(r?P0(n,i,s,r):C0(n)){t.push(l.i,n.i,c.i),bo(n),n=c.next,a=c.next;continue}if(n=c,n===a){o?o===1?(n=I0(Ds(n),t),Mo(n,t,e,i,s,r,2)):o===2&&L0(n,t,e,i,s,r):Mo(Ds(n),t,e,i,s,r,1);break}}}function C0(n){let t=n.prev,e=n,i=n.next;if(ze(t,e,i)>=0)return!1;let s=t.x,r=e.x,o=i.x,a=t.y,l=e.y,c=i.y,h=Math.min(s,r,o),u=Math.min(a,l,c),d=Math.max(s,r,o),f=Math.max(a,l,c),p=i.next;for(;p!==t;){if(p.x>=h&&p.x<=d&&p.y>=u&&p.y<=f&&Qr(s,a,r,l,o,c,p.x,p.y)&&ze(p.prev,p,p.next)>=0)return!1;p=p.next}return!0}function P0(n,t,e,i){let s=n.prev,r=n,o=n.next;if(ze(s,r,o)>=0)return!1;let a=s.x,l=r.x,c=o.x,h=s.y,u=r.y,d=o.y,f=Math.min(a,l,c),p=Math.min(h,u,d),_=Math.max(a,l,c),m=Math.max(h,u,d),g=nh(f,p,t,e,i),y=nh(_,m,t,e,i),b=n.prevZ,x=n.nextZ;for(;b&&b.z>=g&&x&&x.z<=y;){if(b.x>=f&&b.x<=_&&b.y>=p&&b.y<=m&&b!==s&&b!==o&&Qr(a,h,l,u,c,d,b.x,b.y)&&ze(b.prev,b,b.next)>=0||(b=b.prevZ,x.x>=f&&x.x<=_&&x.y>=p&&x.y<=m&&x!==s&&x!==o&&Qr(a,h,l,u,c,d,x.x,x.y)&&ze(x.prev,x,x.next)>=0))return!1;x=x.nextZ}for(;b&&b.z>=g;){if(b.x>=f&&b.x<=_&&b.y>=p&&b.y<=m&&b!==s&&b!==o&&Qr(a,h,l,u,c,d,b.x,b.y)&&ze(b.prev,b,b.next)>=0)return!1;b=b.prevZ}for(;x&&x.z<=y;){if(x.x>=f&&x.x<=_&&x.y>=p&&x.y<=m&&x!==s&&x!==o&&Qr(a,h,l,u,c,d,x.x,x.y)&&ze(x.prev,x,x.next)>=0)return!1;x=x.nextZ}return!0}function I0(n,t){let e=n;do{let i=e.prev,s=e.next.next;!Ar(i,s)&&cf(i,e,e.next,s)&&So(i,s)&&So(s,i)&&(t.push(i.i,e.i,s.i),bo(e),bo(e.next),e=n=s),e=e.next}while(e!==n);return Ds(e)}function L0(n,t,e,i,s,r){let o=n;do{let a=o.next.next;for(;a!==o.prev;){if(o.i!==a.i&&H0(o,a)){let l=hf(o,a);o=Ds(o,o.next),l=Ds(l,l.next),Mo(o,t,e,i,s,r,0),Mo(l,t,e,i,s,r,0);return}a=a.next}o=o.next}while(o!==n)}function D0(n,t,e,i){let s=[];for(let r=0,o=t.length;r<o;r++){let a=t[r]*i,l=r<o-1?t[r+1]*i:n.length,c=af(n,a,l,i,!1);c===c.next&&(c.steiner=!0),s.push(k0(c))}s.sort(U0);for(let r=0;r<s.length;r++)e=N0(s[r],e);return e}function U0(n,t){let e=n.x-t.x;if(e===0&&(e=n.y-t.y,e===0)){let i=(n.next.y-n.y)/(n.next.x-n.x),s=(t.next.y-t.y)/(t.next.x-t.x);e=i-s}return e}function N0(n,t){let e=F0(n,t);if(!e)return t;let i=hf(e,n);return Ds(i,i.next),Ds(e,e.next)}function F0(n,t){let e=t,i=n.x,s=n.y,r=-1/0,o;if(Ar(n,e))return e;do{if(Ar(n,e.next))return e.next;if(s<=e.y&&s>=e.next.y&&e.next.y!==e.y){let u=e.x+(s-e.y)*(e.next.x-e.x)/(e.next.y-e.y);if(u<=i&&u>r&&(r=u,o=e.x<e.next.x?e:e.next,u===i))return o}e=e.next}while(e!==t);if(!o)return null;let a=o,l=o.x,c=o.y,h=1/0;e=o;do{if(i>=e.x&&e.x>=l&&i!==e.x&&lf(s<c?i:r,s,l,c,s<c?r:i,s,e.x,e.y)){let u=Math.abs(s-e.y)/(i-e.x);So(e,n)&&(u<h||u===h&&(e.x>o.x||e.x===o.x&&O0(o,e)))&&(o=e,h=u)}e=e.next}while(e!==a);return o}function O0(n,t){return ze(n.prev,n,t.prev)<0&&ze(t.next,n,n.next)<0}function B0(n,t,e,i){let s=n;do s.z===0&&(s.z=nh(s.x,s.y,t,e,i)),s.prevZ=s.prev,s.nextZ=s.next,s=s.next;while(s!==n);s.prevZ.nextZ=null,s.prevZ=null,z0(s)}function z0(n){let t,e=1;do{let i=n,s;n=null;let r=null;for(t=0;i;){t++;let o=i,a=0;for(let c=0;c<e&&(a++,o=o.nextZ,!!o);c++);let l=e;for(;a>0||l>0&&o;)a!==0&&(l===0||!o||i.z<=o.z)?(s=i,i=i.nextZ,a--):(s=o,o=o.nextZ,l--),r?r.nextZ=s:n=s,s.prevZ=r,r=s;i=o}r.nextZ=null,e*=2}while(t>1);return n}function nh(n,t,e,i,s){return n=(n-e)*s|0,t=(t-i)*s|0,n=(n|n<<8)&16711935,n=(n|n<<4)&252645135,n=(n|n<<2)&858993459,n=(n|n<<1)&1431655765,t=(t|t<<8)&16711935,t=(t|t<<4)&252645135,t=(t|t<<2)&858993459,t=(t|t<<1)&1431655765,n|t<<1}function k0(n){let t=n,e=n;do(t.x<e.x||t.x===e.x&&t.y<e.y)&&(e=t),t=t.next;while(t!==n);return e}function lf(n,t,e,i,s,r,o,a){return(s-o)*(t-a)>=(n-o)*(r-a)&&(n-o)*(i-a)>=(e-o)*(t-a)&&(e-o)*(r-a)>=(s-o)*(i-a)}function Qr(n,t,e,i,s,r,o,a){return!(n===o&&t===a)&&lf(n,t,e,i,s,r,o,a)}function H0(n,t){return n.next.i!==t.i&&n.prev.i!==t.i&&!V0(n,t)&&(So(n,t)&&So(t,n)&&G0(n,t)&&(ze(n.prev,n,t.prev)||ze(n,t.prev,t))||Ar(n,t)&&ze(n.prev,n,n.next)>0&&ze(t.prev,t,t.next)>0)}function ze(n,t,e){return(t.y-n.y)*(e.x-t.x)-(t.x-n.x)*(e.y-t.y)}function Ar(n,t){return n.x===t.x&&n.y===t.y}function cf(n,t,e,i){let s=Ta(ze(n,t,e)),r=Ta(ze(n,t,i)),o=Ta(ze(e,i,n)),a=Ta(ze(e,i,t));return!!(s!==r&&o!==a||s===0&&Ea(n,e,t)||r===0&&Ea(n,i,t)||o===0&&Ea(e,n,i)||a===0&&Ea(e,t,i))}function Ea(n,t,e){return t.x<=Math.max(n.x,e.x)&&t.x>=Math.min(n.x,e.x)&&t.y<=Math.max(n.y,e.y)&&t.y>=Math.min(n.y,e.y)}function Ta(n){return n>0?1:n<0?-1:0}function V0(n,t){let e=n;do{if(e.i!==n.i&&e.next.i!==n.i&&e.i!==t.i&&e.next.i!==t.i&&cf(e,e.next,n,t))return!0;e=e.next}while(e!==n);return!1}function So(n,t){return ze(n.prev,n,n.next)<0?ze(n,t,n.next)>=0&&ze(n,n.prev,t)>=0:ze(n,t,n.prev)<0||ze(n,n.next,t)<0}function G0(n,t){let e=n,i=!1,s=(n.x+t.x)/2,r=(n.y+t.y)/2;do e.y>r!=e.next.y>r&&e.next.y!==e.y&&s<(e.next.x-e.x)*(r-e.y)/(e.next.y-e.y)+e.x&&(i=!i),e=e.next;while(e!==n);return i}function hf(n,t){let e=ih(n.i,n.x,n.y),i=ih(t.i,t.x,t.y),s=n.next,r=t.prev;return n.next=t,t.prev=n,e.next=s,s.prev=e,i.next=e,e.prev=i,r.next=i,i.prev=r,i}function cd(n,t,e,i){let s=ih(n,t,e);return i?(s.next=i.next,s.prev=i,i.next.prev=s,i.next=s):(s.prev=s,s.next=s),s}function bo(n){n.next.prev=n.prev,n.prev.next=n.next,n.prevZ&&(n.prevZ.nextZ=n.nextZ),n.nextZ&&(n.nextZ.prevZ=n.prevZ)}function ih(n,t,e){return{i:n,x:t,y:e,prev:null,next:null,z:0,prevZ:null,nextZ:null,steiner:!1}}function W0(n,t,e,i){let s=0;for(let r=t,o=e-i;r<e;r+=i)s+=(n[o]-n[r])*(n[r+1]+n[o+1]),o=r;return s}var sh=class{static triangulate(t,e,i=2){return R0(t,e,i)}},vi=class n{static area(t){let e=t.length,i=0;for(let s=e-1,r=0;r<e;s=r++)i+=t[s].x*t[r].y-t[r].x*t[s].y;return i*.5}static isClockWise(t){return n.area(t)<0}static triangulateShape(t,e){let i=[],s=[],r=[];hd(t),ud(i,t);let o=t.length;e.forEach(hd);for(let l=0;l<e.length;l++)s.push(o),o+=e[l].length,ud(i,e[l]);let a=sh.triangulate(i,s);for(let l=0;l<a.length;l+=3)r.push(a.slice(l,l+3));return r}};function hd(n){let t=n.length;t>2&&n[t-1].equals(n[0])&&n.pop()}function ud(n,t){for(let e=0;e<t.length;e++)n.push(t[e].x),n.push(t[e].y)}var os=class n extends Pe{constructor(t=new Ve([new at(.5,.5),new at(-.5,.5),new at(-.5,-.5),new at(.5,-.5)]),e={}){super(),this.type="ExtrudeGeometry",this.parameters={shapes:t,options:e},t=Array.isArray(t)?t:[t];let i=this,s=[],r=[];for(let a=0,l=t.length;a<l;a++){let c=t[a];o(c)}this.setAttribute("position",new Kt(s,3)),this.setAttribute("uv",new Kt(r,2)),this.computeVertexNormals();function o(a){let l=[],c=e.curveSegments!==void 0?e.curveSegments:12,h=e.steps!==void 0?e.steps:1,u=e.depth!==void 0?e.depth:1,d=e.bevelEnabled!==void 0?e.bevelEnabled:!0,f=e.bevelThickness!==void 0?e.bevelThickness:.2,p=e.bevelSize!==void 0?e.bevelSize:f-.1,_=e.bevelOffset!==void 0?e.bevelOffset:0,m=e.bevelSegments!==void 0?e.bevelSegments:3,g=e.extrudePath,y=e.UVGenerator!==void 0?e.UVGenerator:X0,b,x=!1,S,E,C,v;if(g){b=g.getSpacedPoints(h),x=!0,d=!1;let it=g.isCatmullRomCurve3?g.closed:!1;S=g.computeFrenetFrames(h,it),E=new D,C=new D,v=new D}d||(m=0,f=0,p=0,_=0);let w=a.extractPoints(c),A=w.shape,L=w.holes;if(!vi.isClockWise(A)){A=A.reverse();for(let it=0,ct=L.length;it<ct;it++){let dt=L[it];vi.isClockWise(dt)&&(L[it]=dt.reverse())}}function P(it){let dt=10000000000000001e-36,ft=it[0];for(let yt=1;yt<=it.length;yt++){let Bt=yt%it.length,Vt=it[Bt],Zt=Vt.x-ft.x,$t=Vt.y-ft.y,N=Zt*Zt+$t*$t,_e=Math.max(Math.abs(Vt.x),Math.abs(Vt.y),Math.abs(ft.x),Math.abs(ft.y)),ie=dt*_e*_e;if(N<=ie){it.splice(Bt,1),yt--;continue}ft=Vt}}P(A),L.forEach(P);let I=L.length,z=A;for(let it=0;it<I;it++){let ct=L[it];A=A.concat(ct)}function H(it,ct,dt){return ct||Jt("ExtrudeGeometry: vec does not exist"),it.clone().addScaledVector(ct,dt)}let X=A.length;function rt(it,ct,dt){let ft,yt,Bt,Vt=it.x-ct.x,Zt=it.y-ct.y,$t=dt.x-it.x,N=dt.y-it.y,_e=Vt*Vt+Zt*Zt,ie=Vt*N-Zt*$t;if(Math.abs(ie)>Number.EPSILON){let R=Math.sqrt(_e),M=Math.sqrt($t*$t+N*N),k=ct.x-Zt/R,W=ct.y+Vt/R,$=dt.x-N/M,mt=dt.y+$t/M,gt=(($-k)*N-(mt-W)*$t)/(Vt*N-Zt*$t);ft=k+Vt*gt-it.x,yt=W+Zt*gt-it.y;let j=ft*ft+yt*yt;if(j<=2)return new at(ft,yt);Bt=Math.sqrt(j/2)}else{let R=!1;Vt>Number.EPSILON?$t>Number.EPSILON&&(R=!0):Vt<-Number.EPSILON?$t<-Number.EPSILON&&(R=!0):Math.sign(Zt)===Math.sign(N)&&(R=!0),R?(ft=-Zt,yt=Vt,Bt=Math.sqrt(_e)):(ft=Vt,yt=Zt,Bt=Math.sqrt(_e/2))}return new at(ft/Bt,yt/Bt)}let J=[];for(let it=0,ct=z.length,dt=ct-1,ft=it+1;it<ct;it++,dt++,ft++)dt===ct&&(dt=0),ft===ct&&(ft=0),J[it]=rt(z[it],z[dt],z[ft]);let tt=[],et,Lt=J.concat();for(let it=0,ct=I;it<ct;it++){let dt=L[it];et=[];for(let ft=0,yt=dt.length,Bt=yt-1,Vt=ft+1;ft<yt;ft++,Bt++,Vt++)Bt===yt&&(Bt=0),Vt===yt&&(Vt=0),et[ft]=rt(dt[ft],dt[Bt],dt[Vt]);tt.push(et),Lt=Lt.concat(et)}let Ct;if(m===0)Ct=vi.triangulateShape(z,L);else{let it=[],ct=[];for(let dt=0;dt<m;dt++){let ft=dt/m,yt=f*Math.cos(ft*Math.PI/2),Bt=p*Math.sin(ft*Math.PI/2)+_;for(let Vt=0,Zt=z.length;Vt<Zt;Vt++){let $t=H(z[Vt],J[Vt],Bt);bt($t.x,$t.y,-yt),ft===0&&it.push($t)}for(let Vt=0,Zt=I;Vt<Zt;Vt++){let $t=L[Vt];et=tt[Vt];let N=[];for(let _e=0,ie=$t.length;_e<ie;_e++){let R=H($t[_e],et[_e],Bt);bt(R.x,R.y,-yt),ft===0&&N.push(R)}ft===0&&ct.push(N)}}Ct=vi.triangulateShape(it,ct)}let se=Ct.length,ee=p+_;for(let it=0;it<X;it++){let ct=d?H(A[it],Lt[it],ee):A[it];x?(C.copy(S.normals[0]).multiplyScalar(ct.x),E.copy(S.binormals[0]).multiplyScalar(ct.y),v.copy(b[0]).add(C).add(E),bt(v.x,v.y,v.z)):bt(ct.x,ct.y,0)}for(let it=1;it<=h;it++)for(let ct=0;ct<X;ct++){let dt=d?H(A[ct],Lt[ct],ee):A[ct];x?(C.copy(S.normals[it]).multiplyScalar(dt.x),E.copy(S.binormals[it]).multiplyScalar(dt.y),v.copy(b[it]).add(C).add(E),bt(v.x,v.y,v.z)):bt(dt.x,dt.y,u/h*it)}for(let it=m-1;it>=0;it--){let ct=it/m,dt=f*Math.cos(ct*Math.PI/2),ft=p*Math.sin(ct*Math.PI/2)+_;for(let yt=0,Bt=z.length;yt<Bt;yt++){let Vt=H(z[yt],J[yt],ft);bt(Vt.x,Vt.y,u+dt)}for(let yt=0,Bt=L.length;yt<Bt;yt++){let Vt=L[yt];et=tt[yt];for(let Zt=0,$t=Vt.length;Zt<$t;Zt++){let N=H(Vt[Zt],et[Zt],ft);x?bt(N.x,N.y+b[h-1].y,b[h-1].x+dt):bt(N.x,N.y,u+dt)}}}re(),K();function re(){let it=s.length/3;if(d){let ct=0,dt=X*ct;for(let ft=0;ft<se;ft++){let yt=Ct[ft];Xt(yt[2]+dt,yt[1]+dt,yt[0]+dt)}ct=h+m*2,dt=X*ct;for(let ft=0;ft<se;ft++){let yt=Ct[ft];Xt(yt[0]+dt,yt[1]+dt,yt[2]+dt)}}else{for(let ct=0;ct<se;ct++){let dt=Ct[ct];Xt(dt[2],dt[1],dt[0])}for(let ct=0;ct<se;ct++){let dt=Ct[ct];Xt(dt[0]+X*h,dt[1]+X*h,dt[2]+X*h)}}i.addGroup(it,s.length/3-it,0)}function K(){let it=s.length/3,ct=0;nt(z,ct),ct+=z.length;for(let dt=0,ft=L.length;dt<ft;dt++){let yt=L[dt];nt(yt,ct),ct+=yt.length}i.addGroup(it,s.length/3-it,1)}function nt(it,ct){let dt=it.length;for(;--dt>=0;){let ft=dt,yt=dt-1;yt<0&&(yt=it.length-1);for(let Bt=0,Vt=h+m*2;Bt<Vt;Bt++){let Zt=X*Bt,$t=X*(Bt+1),N=ct+ft+Zt,_e=ct+yt+Zt,ie=ct+yt+$t,R=ct+ft+$t;St(N,_e,ie,R)}}}function bt(it,ct,dt){l.push(it),l.push(ct),l.push(dt)}function Xt(it,ct,dt){qt(it),qt(ct),qt(dt);let ft=s.length/3,yt=y.generateTopUV(i,s,ft-3,ft-2,ft-1);le(yt[0]),le(yt[1]),le(yt[2])}function St(it,ct,dt,ft){qt(it),qt(ct),qt(ft),qt(ct),qt(dt),qt(ft);let yt=s.length/3,Bt=y.generateSideWallUV(i,s,yt-6,yt-3,yt-2,yt-1);le(Bt[0]),le(Bt[1]),le(Bt[3]),le(Bt[1]),le(Bt[2]),le(Bt[3])}function qt(it){s.push(l[it*3+0]),s.push(l[it*3+1]),s.push(l[it*3+2])}function le(it){r.push(it.x),r.push(it.y)}}}copy(t){return super.copy(t),this.parameters=Object.assign({},t.parameters),this}toJSON(){let t=super.toJSON(),e=this.parameters.shapes,i=this.parameters.options;return q0(e,i,t)}static fromJSON(t,e){let i=[];for(let r=0,o=t.shapes.length;r<o;r++){let a=e[t.shapes[r]];i.push(a)}let s=t.options.extrudePath;return s!==void 0&&(t.options.extrudePath=new Ja[s.type]().fromJSON(s)),new n(i,t.options)}},X0={generateTopUV:function(n,t,e,i,s){let r=t[e*3],o=t[e*3+1],a=t[i*3],l=t[i*3+1],c=t[s*3],h=t[s*3+1];return[new at(r,o),new at(a,l),new at(c,h)]},generateSideWallUV:function(n,t,e,i,s,r){let o=t[e*3],a=t[e*3+1],l=t[e*3+2],c=t[i*3],h=t[i*3+1],u=t[i*3+2],d=t[s*3],f=t[s*3+1],p=t[s*3+2],_=t[r*3],m=t[r*3+1],g=t[r*3+2];return Math.abs(a-h)<Math.abs(o-c)?[new at(o,1-l),new at(c,1-u),new at(d,1-p),new at(_,1-g)]:[new at(a,1-l),new at(h,1-u),new at(f,1-p),new at(m,1-g)]}};function q0(n,t,e){if(e.shapes=[],Array.isArray(n))for(let i=0,s=n.length;i<s;i++){let r=n[i];e.shapes.push(r.uuid)}else e.shapes.push(n.uuid);return e.options=Object.assign({},t),t.extrudePath!==void 0&&(e.options.extrudePath=t.extrudePath.toJSON()),e}var Eo=class n extends Xa{constructor(t=1,e=0){let i=(1+Math.sqrt(5))/2,s=[-1,i,0,1,i,0,-1,-i,0,1,-i,0,0,-1,i,0,1,i,0,-1,-i,0,1,-i,i,0,-1,i,0,1,-i,0,-1,-i,0,1],r=[0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1];super(s,r,t,e),this.type="IcosahedronGeometry",this.parameters={radius:t,detail:e}}static fromJSON(t){return new n(t.radius,t.detail)}},as=class n extends Pe{constructor(t=[new at(0,-.5),new at(.5,0),new at(0,.5)],e=12,i=0,s=Math.PI*2){super(),this.type="LatheGeometry",this.parameters={points:t,segments:e,phiStart:i,phiLength:s},e=Math.floor(e),s=ne(s,0,Math.PI*2);let r=[],o=[],a=[],l=[],c=[],h=1/e,u=new D,d=new at,f=new D,p=new D,_=new D,m=0,g=0;for(let y=0;y<=t.length-1;y++)switch(y){case 0:m=t[y+1].x-t[y].x,g=t[y+1].y-t[y].y,f.x=g*1,f.y=-m,f.z=g*0,_.copy(f),f.normalize(),l.push(f.x,f.y,f.z);break;case t.length-1:l.push(_.x,_.y,_.z);break;default:m=t[y+1].x-t[y].x,g=t[y+1].y-t[y].y,f.x=g*1,f.y=-m,f.z=g*0,p.copy(f),f.x+=_.x,f.y+=_.y,f.z+=_.z,f.normalize(),l.push(f.x,f.y,f.z),_.copy(p)}for(let y=0;y<=e;y++){let b=i+y*h*s,x=Math.sin(b),S=Math.cos(b);for(let E=0;E<=t.length-1;E++){u.x=t[E].x*x,u.y=t[E].y,u.z=t[E].x*S,o.push(u.x,u.y,u.z),d.x=y/e,d.y=E/(t.length-1),a.push(d.x,d.y);let C=l[3*E+0]*x,v=l[3*E+1],w=l[3*E+0]*S;c.push(C,v,w)}}for(let y=0;y<e;y++)for(let b=0;b<t.length-1;b++){let x=b+y*t.length,S=x,E=x+t.length,C=x+t.length+1,v=x+1;r.push(S,E,v),r.push(C,v,E)}this.setIndex(r),this.setAttribute("position",new Kt(o,3)),this.setAttribute("uv",new Kt(a,2)),this.setAttribute("normal",new Kt(c,3))}copy(t){return super.copy(t),this.parameters=Object.assign({},t.parameters),this}static fromJSON(t){return new n(t.points,t.segments,t.phiStart,t.phiLength)}};var hn=class n extends Pe{constructor(t=1,e=1,i=1,s=1){super(),this.type="PlaneGeometry",this.parameters={width:t,height:e,widthSegments:i,heightSegments:s};let r=t/2,o=e/2,a=Math.floor(i),l=Math.floor(s),c=a+1,h=l+1,u=t/a,d=e/l,f=[],p=[],_=[],m=[];for(let g=0;g<h;g++){let y=g*d-o;for(let b=0;b<c;b++){let x=b*u-r;p.push(x,-y,0),_.push(0,0,1),m.push(b/a),m.push(1-g/l)}}for(let g=0;g<l;g++)for(let y=0;y<a;y++){let b=y+c*g,x=y+c*(g+1),S=y+1+c*(g+1),E=y+1+c*g;f.push(b,x,E),f.push(x,S,E)}this.setIndex(f),this.setAttribute("position",new Kt(p,3)),this.setAttribute("normal",new Kt(_,3)),this.setAttribute("uv",new Kt(m,2))}copy(t){return super.copy(t),this.parameters=Object.assign({},t.parameters),this}static fromJSON(t){return new n(t.width,t.height,t.widthSegments,t.heightSegments)}};var Ti=class n extends Pe{constructor(t=new Ve([new at(0,.5),new at(-.5,-.5),new at(.5,-.5)]),e=12){super(),this.type="ShapeGeometry",this.parameters={shapes:t,curveSegments:e};let i=[],s=[],r=[],o=[],a=0,l=0;if(Array.isArray(t)===!1)c(t);else for(let h=0;h<t.length;h++)c(t[h]),this.addGroup(a,l,h),a+=l,l=0;this.setIndex(i),this.setAttribute("position",new Kt(s,3)),this.setAttribute("normal",new Kt(r,3)),this.setAttribute("uv",new Kt(o,2));function c(h){let u=s.length/3,d=h.extractPoints(e),f=d.shape,p=d.holes;vi.isClockWise(f)===!1&&(f=f.reverse());for(let m=0,g=p.length;m<g;m++){let y=p[m];vi.isClockWise(y)===!0&&(p[m]=y.reverse())}let _=vi.triangulateShape(f,p);for(let m=0,g=p.length;m<g;m++){let y=p[m];f=f.concat(y)}for(let m=0,g=f.length;m<g;m++){let y=f[m];s.push(y.x,y.y,0),r.push(0,0,1),o.push(y.x,y.y)}for(let m=0,g=_.length;m<g;m++){let y=_[m],b=y[0]+u,x=y[1]+u,S=y[2]+u;i.push(b,x,S),l+=3}}}copy(t){return super.copy(t),this.parameters=Object.assign({},t.parameters),this}toJSON(){let t=super.toJSON(),e=this.parameters.shapes;return Y0(e,t)}static fromJSON(t,e){let i=[];for(let s=0,r=t.shapes.length;s<r;s++){let o=e[t.shapes[s]];i.push(o)}return new n(i,t.curveSegments)}};function Y0(n,t){if(t.shapes=[],Array.isArray(n))for(let e=0,i=n.length;e<i;e++){let s=n[e];t.shapes.push(s.uuid)}else t.shapes.push(n.uuid);return t}var wi=class n extends Pe{constructor(t=1,e=32,i=16,s=0,r=Math.PI*2,o=0,a=Math.PI){super(),this.type="SphereGeometry",this.parameters={radius:t,widthSegments:e,heightSegments:i,phiStart:s,phiLength:r,thetaStart:o,thetaLength:a},e=Math.max(3,Math.floor(e)),i=Math.max(2,Math.floor(i));let l=Math.min(o+a,Math.PI),c=0,h=[],u=new D,d=new D,f=[],p=[],_=[],m=[];for(let g=0;g<=i;g++){let y=[],b=g/i,x=o+b*a,S=t*Math.cos(x),E=Math.sqrt(t*t-S*S),C=0;g===0&&o===0?C=.5/e:g===i&&l===Math.PI&&(C=-.5/e);for(let v=0;v<=e;v++){let w=v/e,A=s+w*r;u.x=-E*Math.cos(A),u.y=S,u.z=E*Math.sin(A),p.push(u.x,u.y,u.z),d.copy(u).normalize(),_.push(d.x,d.y,d.z),m.push(w+C,1-b),y.push(c++)}h.push(y)}for(let g=0;g<i;g++)for(let y=0;y<e;y++){let b=h[g][y+1],x=h[g][y],S=h[g+1][y],E=h[g+1][y+1];(g!==0||o>0)&&f.push(b,x,E),(g!==i-1||l<Math.PI)&&f.push(x,S,E)}this.setIndex(f),this.setAttribute("position",new Kt(p,3)),this.setAttribute("normal",new Kt(_,3)),this.setAttribute("uv",new Kt(m,2))}copy(t){return super.copy(t),this.parameters=Object.assign({},t.parameters),this}static fromJSON(t){return new n(t.radius,t.widthSegments,t.heightSegments,t.phiStart,t.phiLength,t.thetaStart,t.thetaLength)}};var Ai=class n extends Pe{constructor(t=1,e=.4,i=12,s=48,r=Math.PI*2,o=0,a=Math.PI*2){super(),this.type="TorusGeometry",this.parameters={radius:t,tube:e,radialSegments:i,tubularSegments:s,arc:r,thetaStart:o,thetaLength:a},i=Math.floor(i),s=Math.floor(s);let l=[],c=[],h=[],u=[],d=new D,f=new D,p=new D;for(let _=0;_<=i;_++){let m=o+_/i*a;for(let g=0;g<=s;g++){let y=g/s*r;f.x=(t+e*Math.cos(m))*Math.cos(y),f.y=(t+e*Math.cos(m))*Math.sin(y),f.z=e*Math.sin(m),c.push(f.x,f.y,f.z),d.x=t*Math.cos(y),d.y=t*Math.sin(y),p.subVectors(f,d).normalize(),h.push(p.x,p.y,p.z),u.push(g/s),u.push(_/i)}}for(let _=1;_<=i;_++)for(let m=1;m<=s;m++){let g=(s+1)*_+m-1,y=(s+1)*(_-1)+m-1,b=(s+1)*(_-1)+m,x=(s+1)*_+m;l.push(g,y,x),l.push(y,b,x)}this.setIndex(l),this.setAttribute("position",new Kt(c,3)),this.setAttribute("normal",new Kt(h,3)),this.setAttribute("uv",new Kt(u,2))}copy(t){return super.copy(t),this.parameters=Object.assign({},t.parameters),this}static fromJSON(t){return new n(t.radius,t.tube,t.radialSegments,t.tubularSegments,t.arc,t.thetaStart,t.thetaLength)}};var To=class n extends Pe{constructor(t=new yo(new D(-1,-1,0),new D(-1,1,0),new D(1,1,0)),e=64,i=1,s=8,r=!1){super(),this.type="TubeGeometry",this.parameters={path:t,tubularSegments:e,radius:i,radialSegments:s,closed:r};let o=t.computeFrenetFrames(e,r);this.tangents=o.tangents,this.normals=o.normals,this.binormals=o.binormals;let a=new D,l=new D,c=new at,h=new D,u=[],d=[],f=[],p=[];_(),this.setIndex(p),this.setAttribute("position",new Kt(u,3)),this.setAttribute("normal",new Kt(d,3)),this.setAttribute("uv",new Kt(f,2));function _(){for(let b=0;b<e;b++)m(b);m(r===!1?e:0),y(),g()}function m(b){h=t.getPointAt(b/e,h);let x=o.normals[b],S=o.binormals[b];for(let E=0;E<=s;E++){let C=E/s*Math.PI*2,v=Math.sin(C),w=-Math.cos(C);l.x=w*x.x+v*S.x,l.y=w*x.y+v*S.y,l.z=w*x.z+v*S.z,l.normalize(),d.push(l.x,l.y,l.z),a.x=h.x+i*l.x,a.y=h.y+i*l.y,a.z=h.z+i*l.z,u.push(a.x,a.y,a.z)}}function g(){for(let b=1;b<=e;b++)for(let x=1;x<=s;x++){let S=(s+1)*(b-1)+(x-1),E=(s+1)*b+(x-1),C=(s+1)*b+x,v=(s+1)*(b-1)+x;p.push(S,E,v),p.push(E,C,v)}}function y(){for(let b=0;b<=e;b++)for(let x=0;x<=s;x++)c.x=b/e,c.y=x/s,f.push(c.x,c.y)}}copy(t){return super.copy(t),this.parameters=Object.assign({},t.parameters),this}toJSON(){let t=super.toJSON();return t.path=this.parameters.path.toJSON(),t}static fromJSON(t){return new n(new Ja[t.path.type]().fromJSON(t.path),t.tubularSegments,t.radius,t.radialSegments,t.closed)}};var Us=class extends Qn{constructor(t){super(),this.isShadowMaterial=!0,this.type="ShadowMaterial",this.color=new Gt(0),this.transparent=!0,this.fog=!0,this.setValues(t)}copy(t){return super.copy(t),this.color.copy(t.color),this.fog=t.fog,this}};function ks(n){let t={};for(let e in n){t[e]={};for(let i in n[e]){let s=n[e][i];if(dd(s))s.isRenderTargetTexture?(Yt("UniformsUtils: Textures of render targets cannot be cloned via cloneUniforms() or mergeUniforms()."),t[e][i]=null):t[e][i]=s.clone();else if(Array.isArray(s))if(dd(s[0])){let r=[];for(let o=0,a=s.length;o<a;o++)r[o]=s[o].clone();t[e][i]=r}else t[e][i]=s.slice();else t[e][i]=s}}return t}function bn(n){let t={};for(let e=0;e<n.length;e++){let i=ks(n[e]);for(let s in i)t[s]=i[s]}return t}function dd(n){return n&&(n.isColor||n.isMatrix3||n.isMatrix4||n.isVector2||n.isVector3||n.isVector4||n.isTexture||n.isQuaternion)}function Z0(n){let t=[];for(let e=0;e<n.length;e++)t.push(n[e].clone());return t}function Uh(n){let t=n.getRenderTarget();return t===null?n.outputColorSpace:t.isXRRenderTarget===!0?t.texture.colorSpace:de.workingColorSpace}var uf={clone:ks,merge:bn},J0=`void main() {
	gl_Position = projectionMatrix * modelViewMatrix * vec4( position, 1.0 );
}`,$0=`void main() {
	gl_FragColor = vec4( 1.0, 0.0, 0.0, 1.0 );
}`,Dn=class extends Qn{constructor(t){super(),this.isShaderMaterial=!0,this.type="ShaderMaterial",this.defines={},this.uniforms={},this.uniformsGroups=[],this.vertexShader=J0,this.fragmentShader=$0,this.linewidth=1,this.wireframe=!1,this.wireframeLinewidth=1,this.fog=!1,this.lights=!1,this.clipping=!1,this.forceSinglePass=!0,this.extensions={clipCullDistance:!1,multiDraw:!1},this.defaultAttributeValues={color:[1,1,1],uv:[0,0],uv1:[0,0]},this.index0AttributeName=void 0,this.uniformsNeedUpdate=!1,this.glslVersion=null,t!==void 0&&this.setValues(t)}copy(t){return super.copy(t),this.fragmentShader=t.fragmentShader,this.vertexShader=t.vertexShader,this.uniforms=ks(t.uniforms),this.uniformsGroups=Z0(t.uniformsGroups),this.defines=Object.assign({},t.defines),this.wireframe=t.wireframe,this.wireframeLinewidth=t.wireframeLinewidth,this.fog=t.fog,this.lights=t.lights,this.clipping=t.clipping,this.extensions=Object.assign({},t.extensions),this.glslVersion=t.glslVersion,this.defaultAttributeValues=Object.assign({},t.defaultAttributeValues),this.index0AttributeName=t.index0AttributeName,this.uniformsNeedUpdate=t.uniformsNeedUpdate,this}toJSON(t){let e=super.toJSON(t);e.glslVersion=this.glslVersion,e.uniforms={};for(let s in this.uniforms){let o=this.uniforms[s].value;o&&o.isTexture?e.uniforms[s]={type:"t",value:o.toJSON(t).uuid}:o&&o.isColor?e.uniforms[s]={type:"c",value:o.getHex()}:o&&o.isVector2?e.uniforms[s]={type:"v2",value:o.toArray()}:o&&o.isVector3?e.uniforms[s]={type:"v3",value:o.toArray()}:o&&o.isVector4?e.uniforms[s]={type:"v4",value:o.toArray()}:o&&o.isMatrix3?e.uniforms[s]={type:"m3",value:o.toArray()}:o&&o.isMatrix4?e.uniforms[s]={type:"m4",value:o.toArray()}:e.uniforms[s]={value:o}}Object.keys(this.defines).length>0&&(e.defines=this.defines),e.vertexShader=this.vertexShader,e.fragmentShader=this.fragmentShader,e.lights=this.lights,e.clipping=this.clipping;let i={};for(let s in this.extensions)this.extensions[s]===!0&&(i[s]=!0);return Object.keys(i).length>0&&(e.extensions=i),e}fromJSON(t,e){if(super.fromJSON(t,e),t.uniforms!==void 0)for(let i in t.uniforms){let s=t.uniforms[i];switch(this.uniforms[i]={},s.type){case"t":this.uniforms[i].value=e[s.value]||null;break;case"c":this.uniforms[i].value=new Gt().setHex(s.value);break;case"v2":this.uniforms[i].value=new at().fromArray(s.value);break;case"v3":this.uniforms[i].value=new D().fromArray(s.value);break;case"v4":this.uniforms[i].value=new Be().fromArray(s.value);break;case"m3":this.uniforms[i].value=new Qt().fromArray(s.value);break;case"m4":this.uniforms[i].value=new pe().fromArray(s.value);break;default:this.uniforms[i].value=s.value}}if(t.defines!==void 0&&(this.defines=t.defines),t.vertexShader!==void 0&&(this.vertexShader=t.vertexShader),t.fragmentShader!==void 0&&(this.fragmentShader=t.fragmentShader),t.glslVersion!==void 0&&(this.glslVersion=t.glslVersion),t.extensions!==void 0)for(let i in t.extensions)this.extensions[i]=t.extensions[i];return t.lights!==void 0&&(this.lights=t.lights),t.clipping!==void 0&&(this.clipping=t.clipping),this}},Ka=class extends Dn{constructor(t){super(t),this.isRawShaderMaterial=!0,this.type="RawShaderMaterial"}},fn=class extends Qn{constructor(t){super(),this.isMeshStandardMaterial=!0,this.type="MeshStandardMaterial",this.defines={STANDARD:""},this.color=new Gt(16777215),this.roughness=1,this.metalness=0,this.map=null,this.lightMap=null,this.lightMapIntensity=1,this.aoMap=null,this.aoMapIntensity=1,this.emissive=new Gt(0),this.emissiveIntensity=1,this.emissiveMap=null,this.bumpMap=null,this.bumpScale=1,this.normalMap=null,this.normalMapType=zo,this.normalScale=new at(1,1),this.displacementMap=null,this.displacementScale=1,this.displacementBias=0,this.roughnessMap=null,this.metalnessMap=null,this.alphaMap=null,this.envMap=null,this.envMapRotation=new ui,this.envMapIntensity=1,this.wireframe=!1,this.wireframeLinewidth=1,this.wireframeLinecap="round",this.wireframeLinejoin="round",this.flatShading=!1,this.fog=!0,this.setValues(t)}copy(t){return super.copy(t),this.defines={STANDARD:""},this.color.copy(t.color),this.roughness=t.roughness,this.metalness=t.metalness,this.map=t.map,this.lightMap=t.lightMap,this.lightMapIntensity=t.lightMapIntensity,this.aoMap=t.aoMap,this.aoMapIntensity=t.aoMapIntensity,this.emissive.copy(t.emissive),this.emissiveMap=t.emissiveMap,this.emissiveIntensity=t.emissiveIntensity,this.bumpMap=t.bumpMap,this.bumpScale=t.bumpScale,this.normalMap=t.normalMap,this.normalMapType=t.normalMapType,this.normalScale.copy(t.normalScale),this.displacementMap=t.displacementMap,this.displacementScale=t.displacementScale,this.displacementBias=t.displacementBias,this.roughnessMap=t.roughnessMap,this.metalnessMap=t.metalnessMap,this.alphaMap=t.alphaMap,this.envMap=t.envMap,this.envMapRotation.copy(t.envMapRotation),this.envMapIntensity=t.envMapIntensity,this.wireframe=t.wireframe,this.wireframeLinewidth=t.wireframeLinewidth,this.wireframeLinecap=t.wireframeLinecap,this.wireframeLinejoin=t.wireframeLinejoin,this.flatShading=t.flatShading,this.fog=t.fog,this}},Rr=class extends fn{constructor(t){super(),this.isMeshPhysicalMaterial=!0,this.defines={STANDARD:"",PHYSICAL:""},this.type="MeshPhysicalMaterial",this.anisotropyRotation=0,this.anisotropyMap=null,this.clearcoatMap=null,this.clearcoatRoughness=0,this.clearcoatRoughnessMap=null,this.clearcoatNormalScale=new at(1,1),this.clearcoatNormalMap=null,this.ior=1.5,Object.defineProperty(this,"reflectivity",{get:function(){return ne(2.5*(this.ior-1)/(this.ior+1),0,1)},set:function(e){this.ior=(1+.4*e)/(1-.4*e)}}),this.iridescenceMap=null,this.iridescenceIOR=1.3,this.iridescenceThicknessRange=[100,400],this.iridescenceThicknessMap=null,this.sheenColor=new Gt(0),this.sheenColorMap=null,this.sheenRoughness=1,this.sheenRoughnessMap=null,this.transmissionMap=null,this.thickness=0,this.thicknessMap=null,this.attenuationDistance=1/0,this.attenuationColor=new Gt(1,1,1),this.specularIntensity=1,this.specularIntensityMap=null,this.specularColor=new Gt(1,1,1),this.specularColorMap=null,this._anisotropy=0,this._clearcoat=0,this._dispersion=0,this._iridescence=0,this._retroreflectivity=0,this._sheen=0,this._transmission=0,this.setValues(t)}get anisotropy(){return this._anisotropy}set anisotropy(t){this._anisotropy>0!=t>0&&this.version++,this._anisotropy=t}get clearcoat(){return this._clearcoat}set clearcoat(t){this._clearcoat>0!=t>0&&this.version++,this._clearcoat=t}get iridescence(){return this._iridescence}set iridescence(t){this._iridescence>0!=t>0&&this.version++,this._iridescence=t}get dispersion(){return this._dispersion}set dispersion(t){this._dispersion>0!=t>0&&this.version++,this._dispersion=t}get retroreflectivity(){return this._retroreflectivity}set retroreflectivity(t){this._retroreflectivity>0!=t>0&&this.version++,this._retroreflectivity=t}get sheen(){return this._sheen}set sheen(t){this._sheen>0!=t>0&&this.version++,this._sheen=t}get transmission(){return this._transmission}set transmission(t){this._transmission>0!=t>0&&this.version++,this._transmission=t}copy(t){return super.copy(t),this.defines={STANDARD:"",PHYSICAL:""},this.anisotropy=t.anisotropy,this.anisotropyRotation=t.anisotropyRotation,this.anisotropyMap=t.anisotropyMap,this.clearcoat=t.clearcoat,this.clearcoatMap=t.clearcoatMap,this.clearcoatRoughness=t.clearcoatRoughness,this.clearcoatRoughnessMap=t.clearcoatRoughnessMap,this.clearcoatNormalMap=t.clearcoatNormalMap,this.clearcoatNormalScale.copy(t.clearcoatNormalScale),this.dispersion=t.dispersion,this.ior=t.ior,this.iridescence=t.iridescence,this.iridescenceMap=t.iridescenceMap,this.iridescenceIOR=t.iridescenceIOR,this.iridescenceThicknessRange=[...t.iridescenceThicknessRange],this.iridescenceThicknessMap=t.iridescenceThicknessMap,this.retroreflectivity=t.retroreflectivity,this.sheen=t.sheen,this.sheenColor.copy(t.sheenColor),this.sheenColorMap=t.sheenColorMap,this.sheenRoughness=t.sheenRoughness,this.sheenRoughnessMap=t.sheenRoughnessMap,this.transmission=t.transmission,this.transmissionMap=t.transmissionMap,this.thickness=t.thickness,this.thicknessMap=t.thicknessMap,this.attenuationDistance=t.attenuationDistance,this.attenuationColor.copy(t.attenuationColor),this.specularIntensity=t.specularIntensity,this.specularIntensityMap=t.specularIntensityMap,this.specularColor.copy(t.specularColor),this.specularColorMap=t.specularColorMap,this}};var Cr=class extends Qn{constructor(t){super(),this.isMeshToonMaterial=!0,this.defines={TOON:""},this.type="MeshToonMaterial",this.color=new Gt(16777215),this.map=null,this.gradientMap=null,this.lightMap=null,this.lightMapIntensity=1,this.aoMap=null,this.aoMapIntensity=1,this.emissive=new Gt(0),this.emissiveIntensity=1,this.emissiveMap=null,this.bumpMap=null,this.bumpScale=1,this.normalMap=null,this.normalMapType=zo,this.normalScale=new at(1,1),this.displacementMap=null,this.displacementScale=1,this.displacementBias=0,this.alphaMap=null,this.wireframe=!1,this.wireframeLinewidth=1,this.wireframeLinecap="round",this.wireframeLinejoin="round",this.fog=!0,this.setValues(t)}copy(t){return super.copy(t),this.color.copy(t.color),this.map=t.map,this.gradientMap=t.gradientMap,this.lightMap=t.lightMap,this.lightMapIntensity=t.lightMapIntensity,this.aoMap=t.aoMap,this.aoMapIntensity=t.aoMapIntensity,this.emissive.copy(t.emissive),this.emissiveMap=t.emissiveMap,this.emissiveIntensity=t.emissiveIntensity,this.bumpMap=t.bumpMap,this.bumpScale=t.bumpScale,this.normalMap=t.normalMap,this.normalMapType=t.normalMapType,this.normalScale.copy(t.normalScale),this.displacementMap=t.displacementMap,this.displacementScale=t.displacementScale,this.displacementBias=t.displacementBias,this.alphaMap=t.alphaMap,this.wireframe=t.wireframe,this.wireframeLinewidth=t.wireframeLinewidth,this.wireframeLinecap=t.wireframeLinecap,this.wireframeLinejoin=t.wireframeLinejoin,this.fog=t.fog,this}};var ja=class extends Qn{constructor(t){super(),this.isMeshDepthMaterial=!0,this.type="MeshDepthMaterial",this.depthPacking=Xd,this.map=null,this.alphaMap=null,this.displacementMap=null,this.displacementScale=1,this.displacementBias=0,this.wireframe=!1,this.wireframeLinewidth=1,this.setValues(t)}copy(t){return super.copy(t),this.depthPacking=t.depthPacking,this.map=t.map,this.alphaMap=t.alphaMap,this.displacementMap=t.displacementMap,this.displacementScale=t.displacementScale,this.displacementBias=t.displacementBias,this.wireframe=t.wireframe,this.wireframeLinewidth=t.wireframeLinewidth,this}},Qa=class extends Qn{constructor(t){super(),this.isMeshDistanceMaterial=!0,this.type="MeshDistanceMaterial",this.map=null,this.alphaMap=null,this.displacementMap=null,this.displacementScale=1,this.displacementBias=0,this.setValues(t)}copy(t){return super.copy(t),this.map=t.map,this.alphaMap=t.alphaMap,this.displacementMap=t.displacementMap,this.displacementScale=t.displacementScale,this.displacementBias=t.displacementBias,this}};function ar(n,t){return!n||n.constructor===t?n:typeof t.BYTES_PER_ELEMENT=="number"?new t(n):Array.prototype.slice.call(n)}function Jc(n){return n!==void 0&&n.inTangents!==void 0&&n.outTangents!==void 0}var ls=class{constructor(t,e,i,s){this.parameterPositions=t,this._cachedIndex=0,this.resultBuffer=s!==void 0?s:new e.constructor(i),this.sampleValues=e,this.valueSize=i,this.settings=null,this.DefaultSettings_={}}evaluate(t){let e=this.parameterPositions,i=this._cachedIndex,s=e[i],r=e[i-1];n:{t:{let o;e:{i:if(!(t<s)){for(let a=i+2;;){if(s===void 0){if(t<r)break i;return i=e.length,this._cachedIndex=i,this.copySampleValue_(i-1)}if(i===a)break;if(r=s,s=e[++i],t<s)break t}o=e.length;break e}if(!(t>=r)){let a=e[1];t<a&&(i=2,r=a);for(let l=i-2;;){if(r===void 0)return this._cachedIndex=0,this.copySampleValue_(0);if(i===l)break;if(s=r,r=e[--i-1],t>=r)break t}o=i,i=0;break e}break n}for(;i<o;){let a=i+o>>>1;t<e[a]?o=a:i=a+1}if(s=e[i],r=e[i-1],r===void 0)return this._cachedIndex=0,this.copySampleValue_(0);if(s===void 0)return i=e.length,this._cachedIndex=i,this.copySampleValue_(i-1)}this._cachedIndex=i,this.intervalChanged_(i,r,s)}return this.interpolate_(i,r,t,s)}getSettings_(){return this.settings||this.DefaultSettings_}copySampleValue_(t){let e=this.resultBuffer,i=this.sampleValues,s=this.valueSize,r=t*s;for(let o=0;o!==s;++o)e[o]=i[r+o];return e}interpolate_(){throw new Error("THREE.Interpolant: Call to abstract method.")}intervalChanged_(){}},tl=class extends ls{constructor(t,e,i,s){super(t,e,i,s),this._weightPrev=-0,this._offsetPrev=-0,this._weightNext=-0,this._offsetNext=-0,this.DefaultSettings_={endingStart:jc,endingEnd:jc}}intervalChanged_(t,e,i){let s=this.parameterPositions,r=t-2,o=t+1,a=s[r],l=s[o];if(a===void 0)switch(this.getSettings_().endingStart){case Qc:r=t,a=2*e-i;break;case th:r=s.length-2,a=e+s[r]-s[r+1];break;default:r=t,a=i}if(l===void 0)switch(this.getSettings_().endingEnd){case Qc:o=t,l=2*i-e;break;case th:o=1,l=i+s[1]-s[0];break;default:o=t-1,l=e}let c=(i-e)*.5,h=this.valueSize;this._weightPrev=c/(e-a),this._weightNext=c/(l-i),this._offsetPrev=r*h,this._offsetNext=o*h}interpolate_(t,e,i,s){let r=this.resultBuffer,o=this.sampleValues,a=this.valueSize,l=t*a,c=l-a,h=this._offsetPrev,u=this._offsetNext,d=this._weightPrev,f=this._weightNext,p=(i-e)/(s-e),_=p*p,m=_*p,g=-d*m+2*d*_-d*p,y=(1+d)*m+(-1.5-2*d)*_+(-.5+d)*p+1,b=(-1-f)*m+(1.5+f)*_+.5*p,x=f*m-f*_;for(let S=0;S!==a;++S)r[S]=g*o[h+S]+y*o[c+S]+b*o[l+S]+x*o[u+S];return r}},el=class extends ls{constructor(t,e,i,s){super(t,e,i,s)}interpolate_(t,e,i,s){let r=this.resultBuffer,o=this.sampleValues,a=this.valueSize,l=t*a,c=l-a,h=(i-e)/(s-e),u=1-h;for(let d=0;d!==a;++d)r[d]=o[c+d]*u+o[l+d]*h;return r}},nl=class extends ls{constructor(t,e,i,s){super(t,e,i,s)}interpolate_(t){return this.copySampleValue_(t-1)}},il=class extends ls{interpolate_(t,e,i,s){let r=this.resultBuffer,o=this.sampleValues,a=this.valueSize,l=t*a,c=l-a,h=this.inTangents,u=this.outTangents;if(!h||!u){let p=(i-e)/(s-e),_=1-p;for(let m=0;m!==a;++m)r[m]=o[c+m]*_+o[l+m]*p;return r}let d=a*2,f=t-1;for(let p=0;p!==a;++p){let _=o[c+p],m=o[l+p],g=f*d+p*2,y=u[g],b=u[g+1],x=t*d+p*2,S=h[x],E=h[x+1],C=j0(i,e,y,S,s);r[p]=df(C,_,b,E,m)}return r}};function df(n,t,e,i,s){let r=1-n;return r*r*r*t+3*r*r*n*e+3*r*n*n*i+n*n*n*s}function K0(n,t,e,i,s){let r=1-n;return 3*r*r*(e-t)+6*r*n*(i-e)+3*n*n*(s-i)}function j0(n,t,e,i,s){let r=(n-t)/(s-t);for(let o=0;o<8;o++){let a=df(r,t,e,i,s)-n;if(Math.abs(a)<1e-10)break;let l=K0(r,t,e,i,s);if(Math.abs(l)<1e-10)break;r=Math.max(0,Math.min(1,r-a/l))}return r}var qn=class{constructor(t,e,i,s){if(t===void 0)throw new Error("THREE.KeyframeTrack: track name is undefined");if(e===void 0||e.length===0)throw new Error("THREE.KeyframeTrack: no keyframes in track named "+t);this.name=t,this.times=ar(e,this.TimeBufferType),this.values=ar(i,this.ValueBufferType),this.setInterpolation(s||this.DefaultInterpolation)}static toJSON(t){let e=t.constructor,i;if(e.toJSON!==this.toJSON)i=e.toJSON(t);else{i={name:t.name,times:ar(t.times,Array),values:ar(t.values,Array)};let s=t.getInterpolation();s!==t.DefaultInterpolation&&(i.interpolation=s),Jc(t.settings)&&(i.settings={inTangents:ar(t.settings.inTangents,Array),outTangents:ar(t.settings.outTangents,Array)})}return i.type=t.ValueTypeName,i}InterpolantFactoryMethodDiscrete(t){return new nl(this.times,this.values,this.getValueSize(),t)}InterpolantFactoryMethodLinear(t){return new el(this.times,this.values,this.getValueSize(),t)}InterpolantFactoryMethodSmooth(t){return new tl(this.times,this.values,this.getValueSize(),t)}InterpolantFactoryMethodBezier(t){let e=new il(this.times,this.values,this.getValueSize(),t);return this.settings&&(e.inTangents=this.settings.inTangents,e.outTangents=this.settings.outTangents),e}setInterpolation(t){let e;switch(t){case so:e=this.InterpolantFactoryMethodDiscrete;break;case ka:e=this.InterpolantFactoryMethodLinear;break;case Ra:e=this.InterpolantFactoryMethodSmooth;break;case Kc:e=this.InterpolantFactoryMethodBezier;break}if(e===void 0){let i="unsupported interpolation for "+this.ValueTypeName+" keyframe track named "+this.name;if(this.createInterpolant===void 0)if(t!==this.DefaultInterpolation)this.setInterpolation(this.DefaultInterpolation);else throw new Error(i);return Yt("KeyframeTrack:",i),this}return this.createInterpolant=e,this}getInterpolation(){switch(this.createInterpolant){case this.InterpolantFactoryMethodDiscrete:return so;case this.InterpolantFactoryMethodLinear:return ka;case this.InterpolantFactoryMethodSmooth:return Ra;case this.InterpolantFactoryMethodBezier:return Kc}}getValueSize(){return this.values.length/this.times.length}shift(t){if(t!==0){let e=this.times;for(let i=0,s=e.length;i!==s;++i)e[i]+=t}return this}scale(t){if(t!==1){let e=this.times;for(let i=0,s=e.length;i!==s;++i)e[i]*=t;Jc(this.settings)&&(fd(this.settings.inTangents,t),fd(this.settings.outTangents,t))}return this}trim(t,e){let i=this.times,s=i.length,r=0,o=s-1;for(;r!==s&&i[r]<t;)++r;for(;o!==-1&&i[o]>e;)--o;if(++o,r!==0||o!==s){r>=o&&(o=Math.max(o,1),r=o-1);let a=this.getValueSize();this.times=i.slice(r,o),this.values=this.values.slice(r*a,o*a)}return this}validate(){let t=!0,e=this.getValueSize();e-Math.floor(e)!==0&&(Jt("KeyframeTrack: Invalid value size in track.",this),t=!1);let i=this.times,s=this.values,r=i.length;r===0&&(Jt("KeyframeTrack: Track is empty.",this),t=!1);let o=null;for(let a=0;a!==r;a++){let l=i[a];if(typeof l=="number"&&isNaN(l)){Jt("KeyframeTrack: Time is not a valid number.",this,a,l),t=!1;break}if(o!==null&&o>l){Jt("KeyframeTrack: Out of order keys.",this,a,l,o),t=!1;break}o=l}if(s!==void 0&&zp(s))for(let a=0,l=s.length;a!==l;++a){let c=s[a];if(isNaN(c)){Jt("KeyframeTrack: Value is not a valid number.",this,a,c),t=!1;break}}return t}optimize(){let t=this.times.slice(),e=this.values.slice(),i=this.getValueSize(),s=this.getInterpolation()===Ra,r=t.length-1,o=1;for(let a=1;a<r;++a){let l=!1,c=t[a],h=t[a+1];if(c!==h&&(a!==1||c!==t[0]))if(s)l=!0;else{let u=a*i,d=u-i,f=u+i;for(let p=0;p!==i;++p){let _=e[u+p];if(_!==e[d+p]||_!==e[f+p]){l=!0;break}}}if(l){if(a!==o){t[o]=t[a];let u=a*i,d=o*i;for(let f=0;f!==i;++f)e[d+f]=e[u+f]}++o}}if(r>0){t[o]=t[r];for(let a=r*i,l=o*i,c=0;c!==i;++c)e[l+c]=e[a+c];++o}return o!==t.length?(this.times=t.slice(0,o),this.values=e.slice(0,o*i)):(this.times=t,this.values=e),this}clone(){let t=this.times.slice(),e=this.values.slice(),i=this.constructor,s=new i(this.name,t,e);return s.createInterpolant=this.createInterpolant,Jc(this.settings)&&(s.settings={inTangents:this.settings.inTangents.slice(),outTangents:this.settings.outTangents.slice()}),s}};function fd(n,t){for(let e=0,i=n.length;e!==i;e+=2)n[e]*=t}qn.prototype.ValueTypeName="";qn.prototype.TimeBufferType=Float32Array;qn.prototype.ValueBufferType=Float32Array;qn.prototype.DefaultInterpolation=ka;var cs=class extends qn{constructor(t,e,i){super(t,e,i)}};cs.prototype.ValueTypeName="bool";cs.prototype.ValueBufferType=Array;cs.prototype.DefaultInterpolation=so;cs.prototype.InterpolantFactoryMethodLinear=void 0;cs.prototype.InterpolantFactoryMethodSmooth=void 0;var sl=class extends qn{constructor(t,e,i,s){super(t,e,i,s)}};sl.prototype.ValueTypeName="color";var rl=class extends qn{constructor(t,e,i,s){super(t,e,i,s)}};rl.prototype.ValueTypeName="number";var ol=class extends ls{constructor(t,e,i,s){super(t,e,i,s)}interpolate_(t,e,i,s){let r=this.resultBuffer,o=this.sampleValues,a=this.valueSize,l=(i-e)/(s-e),c=t*a;for(let h=c+a;c!==h;c+=4)Mn.slerpFlat(r,0,o,c-a,o,c,l);return r}},wo=class extends qn{constructor(t,e,i,s){super(t,e,i,s)}InterpolantFactoryMethodLinear(t){return new ol(this.times,this.values,this.getValueSize(),t)}};wo.prototype.ValueTypeName="quaternion";wo.prototype.InterpolantFactoryMethodSmooth=void 0;var hs=class extends qn{constructor(t,e,i){super(t,e,i)}};hs.prototype.ValueTypeName="string";hs.prototype.ValueBufferType=Array;hs.prototype.DefaultInterpolation=so;hs.prototype.InterpolantFactoryMethodLinear=void 0;hs.prototype.InterpolantFactoryMethodSmooth=void 0;var al=class extends qn{constructor(t,e,i,s){super(t,e,i,s)}};al.prototype.ValueTypeName="vector";var Pa={enabled:!1,files:{},add:function(n,t){this.enabled!==!1&&(pd(n)||(this.files[n]=t))},get:function(n){if(this.enabled!==!1&&!pd(n))return this.files[n]},remove:function(n){delete this.files[n]},clear:function(){this.files={}}};function pd(n){try{let t=n.slice(n.indexOf(":")+1);return new URL(t).protocol==="blob:"}catch{return!1}}var ll=class{constructor(t,e,i){let s=this,r=!1,o=0,a=0,l,c=[];this.onStart=void 0,this.onLoad=t,this.onProgress=e,this.onError=i,this._abortController=null,this.itemStart=function(h){a++,r===!1&&s.onStart!==void 0&&s.onStart(h,o,a),r=!0},this.itemEnd=function(h){o++,s.onProgress!==void 0&&s.onProgress(h,o,a),o===a&&(r=!1,s.onLoad!==void 0&&s.onLoad())},this.itemError=function(h){s.onError!==void 0&&s.onError(h)},this.resolveURL=function(h){return h=h.normalize("NFC"),l?l(h):h},this.setURLModifier=function(h){return l=h,this},this.addHandler=function(h,u){return c.push(h,u),this},this.removeHandler=function(h){let u=c.indexOf(h);return u!==-1&&c.splice(u,2),this},this.getHandler=function(h){for(let u=0,d=c.length;u<d;u+=2){let f=c[u],p=c[u+1];if(f.global&&(f.lastIndex=0),f.test(h))return p}return null},this.abort=function(){return this.abortController.abort(),this._abortController=null,this}}get abortController(){return this._abortController||(this._abortController=new AbortController),this._abortController}},ff=new ll,Pr=class{constructor(t){this.manager=t!==void 0?t:ff,this.crossOrigin="anonymous",this.withCredentials=!1,this.path="",this.resourcePath="",this.requestHeader={},typeof __THREE_DEVTOOLS__<"u"&&__THREE_DEVTOOLS__.dispatchEvent(new CustomEvent("observe",{detail:this}))}load(){}loadAsync(t,e){let i=this;return new Promise(function(s,r){i.load(t,s,e,r)})}parse(){}setCrossOrigin(t){return this.crossOrigin=t,this}setWithCredentials(t){return this.withCredentials=t,this}setPath(t){return this.path=t,this}setResourcePath(t){return this.resourcePath=t,this}setRequestHeader(t){return this.requestHeader=t,this}abort(){return this}};Pr.DEFAULT_MATERIAL_NAME="__DEFAULT";var lr=new WeakMap,cl=class extends Pr{constructor(t){super(t)}load(t,e,i,s){this.path!==void 0&&(t=this.path+t),t=this.manager.resolveURL(t);let r=this,o=Pa.get(`image:${t}`);if(o!==void 0){if(o.complete===!0)r.manager.itemStart(t),setTimeout(function(){e&&e(o),r.manager.itemEnd(t)},0);else{let u=lr.get(o);u===void 0&&(u=[],lr.set(o,u)),u.push({onLoad:e,onError:s})}return o}let a=mr("img");function l(){h(),e&&e(this);let u=lr.get(this)||[];for(let d=0;d<u.length;d++){let f=u[d];f.onLoad&&f.onLoad(this)}lr.delete(this),r.manager.itemEnd(t)}function c(u){h(),s&&s(u),Pa.remove(`image:${t}`);let d=lr.get(this)||[];for(let f=0;f<d.length;f++){let p=d[f];p.onError&&p.onError(u)}lr.delete(this),r.manager.itemError(t),r.manager.itemEnd(t)}function h(){a.removeEventListener("load",l,!1),a.removeEventListener("error",c,!1)}return a.addEventListener("load",l,!1),a.addEventListener("error",c,!1),t.slice(0,5)!=="data:"&&this.crossOrigin!==void 0&&(a.crossOrigin=this.crossOrigin),Pa.add(`image:${t}`,a),r.manager.itemStart(t),a.src=t,a}};var Ao=class extends Pr{constructor(t){super(t)}load(t,e,i,s){let r=new Sn,o=new cl(this.manager);return o.setCrossOrigin(this.crossOrigin),o.setPath(this.path),o.load(t,function(a){r.image=a,r.needsUpdate=!0,e!==void 0&&e(r)},i,s),r}},Ro=class extends qe{constructor(t,e=1){super(),this.isLight=!0,this.type="Light",this.color=new Gt(t),this.intensity=e}copy(t,e){return super.copy(t,e),this.color.copy(t.color),this.intensity=t.intensity,this}toJSON(t){let e=super.toJSON(t);return e.object.color=this.color.getHex(),e.object.intensity=this.intensity,e}},Ns=class extends Ro{constructor(t,e,i){super(t,i),this.isHemisphereLight=!0,this.type="HemisphereLight",this.position.copy(qe.DEFAULT_UP),this.updateMatrix(),this.groundColor=new Gt(e)}copy(t,e){return super.copy(t,e),this.groundColor.copy(t.groundColor),this}toJSON(t){let e=super.toJSON(t);return e.object.groundColor=this.groundColor.getHex(),e}},$c=new pe,md=new D,gd=new D,hl=class{constructor(t){this.camera=t,this.intensity=1,this.bias=0,this.biasNode=null,this.normalBias=0,this.radius=1,this.blurSamples=8,this.mapSize=new at(512,512),this.mapType=zn,this.map=null,this.mapPass=null,this.matrix=new pe,this.autoUpdate=!0,this.needsUpdate=!1,this._frustum=new Sr,this._frameExtents=new at(1,1),this._viewportCount=1,this._viewports=[new Be(0,0,1,1)]}getViewportCount(){return this._viewportCount}getCamera(){return this.camera}getFrustum(){return this._frustum}updateMatrices(t){let e=this.camera;md.setFromMatrixPosition(t.matrixWorld),e.position.copy(md),gd.setFromMatrixPosition(t.target.matrixWorld),e.lookAt(gd),e.updateMatrixWorld(),this._updateMatrix(e,this.matrix,this._frustum)}_updateMatrix(t,e,i,s){$c.multiplyMatrices(t.projectionMatrix,t.matrixWorldInverse),i.setFromProjectionMatrix($c,t.coordinateSystem,t.reversedDepth);let r=this._frameExtents,o=s?s.z/r.x:1,a=s?s.w/r.y:1,l=s?s.x/r.x:0,c=s?s.y/r.y:0;t.coordinateSystem===pr||t.reversedDepth?e.set(.5*o,0,0,.5*o+l,0,.5*a,0,.5*a+c,0,0,1,0,0,0,0,1):e.set(.5*o,0,0,.5*o+l,0,.5*a,0,.5*a+c,0,0,.5,.5,0,0,0,1),e.multiply($c)}getViewport(t){return this._viewports[t]}getFrameExtents(){return this._frameExtents}dispose(){this.map&&this.map.dispose(),this.mapPass&&this.mapPass.dispose()}copy(t){return this.camera=t.camera.clone(),this.intensity=t.intensity,this.bias=t.bias,this.radius=t.radius,this.autoUpdate=t.autoUpdate,this.needsUpdate=t.needsUpdate,this.normalBias=t.normalBias,this.blurSamples=t.blurSamples,this.mapSize.copy(t.mapSize),this.biasNode=t.biasNode,this}clone(){return new this.constructor().copy(this)}toJSON(){let t={};return t.intensity=this.intensity,t.bias=this.bias,t.normalBias=this.normalBias,t.radius=this.radius,t.blurSamples=this.blurSamples,t.mapSize=this.mapSize.toArray(),t.camera=this.camera.toJSON(!1).object,delete t.camera.matrix,t}},wa=new D,Aa=new Mn,xi=new D,Co=class extends qe{constructor(){super(),this.isCamera=!0,this.type="Camera",this.matrixWorldInverse=new pe,this.projectionMatrix=new pe,this.projectionMatrixInverse=new pe,this.coordinateSystem=ci,this._reversedDepth=!1}get reversedDepth(){return this._reversedDepth}copy(t,e){return super.copy(t,e),this.matrixWorldInverse.copy(t.matrixWorldInverse),this.projectionMatrix.copy(t.projectionMatrix),this.projectionMatrixInverse.copy(t.projectionMatrixInverse),this.coordinateSystem=t.coordinateSystem,this}getWorldDirection(t){return super.getWorldDirection(t).negate()}updateMatrixWorld(t){super.updateMatrixWorld(t),this.matrixWorld.decompose(wa,Aa,xi),xi.x===1&&xi.y===1&&xi.z===1?this.matrixWorldInverse.copy(this.matrixWorld).invert():this.matrixWorldInverse.compose(wa,Aa,xi.set(1,1,1)).invert()}updateWorldMatrix(t,e,i=!1){super.updateWorldMatrix(t,e,i),this.matrixWorld.decompose(wa,Aa,xi),xi.x===1&&xi.y===1&&xi.z===1?this.matrixWorldInverse.copy(this.matrixWorld).invert():this.matrixWorldInverse.compose(wa,Aa,xi.set(1,1,1)).invert()}clone(){return new this.constructor().copy(this)}},ns=new D,_d=new at,xd=new at,an=class extends Co{constructor(t=50,e=1,i=.1,s=2e3){super(),this.isPerspectiveCamera=!0,this.type="PerspectiveCamera",this.fov=t,this.zoom=1,this.near=i,this.far=s,this.focus=10,this.aspect=e,this.view=null,this.filmGauge=35,this.filmOffset=0,this.updateProjectionMatrix()}copy(t,e){return super.copy(t,e),this.fov=t.fov,this.zoom=t.zoom,this.near=t.near,this.far=t.far,this.focus=t.focus,this.aspect=t.aspect,this.view=t.view===null?null:Object.assign({},t.view),this.filmGauge=t.filmGauge,this.filmOffset=t.filmOffset,this}setFocalLength(t){let e=.5*this.getFilmHeight()/t;this.fov=_r*2*Math.atan(e),this.updateProjectionMatrix()}getFocalLength(){let t=Math.tan(to*.5*this.fov);return .5*this.getFilmHeight()/t}getEffectiveFOV(){return _r*2*Math.atan(Math.tan(to*.5*this.fov)/this.zoom)}getFilmWidth(){return this.filmGauge*Math.min(this.aspect,1)}getFilmHeight(){return this.filmGauge/Math.max(this.aspect,1)}getViewBounds(t,e,i){ns.set(-1,-1,.5).applyMatrix4(this.projectionMatrixInverse),e.set(ns.x,ns.y).multiplyScalar(-t/ns.z),ns.set(1,1,.5).applyMatrix4(this.projectionMatrixInverse),i.set(ns.x,ns.y).multiplyScalar(-t/ns.z)}getViewSize(t,e){return this.getViewBounds(t,_d,xd),e.subVectors(xd,_d)}setViewOffset(t,e,i,s,r,o){this.aspect=t/e,this.view===null&&(this.view={enabled:!0,fullWidth:1,fullHeight:1,offsetX:0,offsetY:0,width:1,height:1}),this.view.enabled=!0,this.view.fullWidth=t,this.view.fullHeight=e,this.view.offsetX=i,this.view.offsetY=s,this.view.width=r,this.view.height=o,this.updateProjectionMatrix()}clearViewOffset(){this.view!==null&&(this.view.enabled=!1),this.updateProjectionMatrix()}updateProjectionMatrix(){let t=this.near,e=t*Math.tan(to*.5*this.fov)/this.zoom,i=2*e,s=this.aspect*i,r=-.5*s,o=this.view;if(this.view!==null&&this.view.enabled){let l=o.fullWidth,c=o.fullHeight;r+=o.offsetX*s/l,e-=o.offsetY*i/c,s*=o.width/l,i*=o.height/c}let a=this.filmOffset;a!==0&&(r+=t*a/this.getFilmWidth()),this.projectionMatrix.makePerspective(r,r+s,e,e-i,t,this.far,this.coordinateSystem,this.reversedDepth),this.projectionMatrixInverse.copy(this.projectionMatrix).invert()}toJSON(t){let e=super.toJSON(t);return e.object.fov=this.fov,e.object.zoom=this.zoom,e.object.near=this.near,e.object.far=this.far,e.object.focus=this.focus,e.object.aspect=this.aspect,this.view!==null&&(e.object.view=Object.assign({},this.view)),e.object.filmGauge=this.filmGauge,e.object.filmOffset=this.filmOffset,e}};var us=class extends Co{constructor(t=-1,e=1,i=1,s=-1,r=.1,o=2e3){super(),this.isOrthographicCamera=!0,this.type="OrthographicCamera",this.zoom=1,this.view=null,this.left=t,this.right=e,this.top=i,this.bottom=s,this.near=r,this.far=o,this.updateProjectionMatrix()}copy(t,e){return super.copy(t,e),this.left=t.left,this.right=t.right,this.top=t.top,this.bottom=t.bottom,this.near=t.near,this.far=t.far,this.zoom=t.zoom,this.view=t.view===null?null:Object.assign({},t.view),this}setViewOffset(t,e,i,s,r,o){this.view===null&&(this.view={enabled:!0,fullWidth:1,fullHeight:1,offsetX:0,offsetY:0,width:1,height:1}),this.view.enabled=!0,this.view.fullWidth=t,this.view.fullHeight=e,this.view.offsetX=i,this.view.offsetY=s,this.view.width=r,this.view.height=o,this.updateProjectionMatrix()}clearViewOffset(){this.view!==null&&(this.view.enabled=!1),this.updateProjectionMatrix()}updateProjectionMatrix(){let t=(this.right-this.left)/(2*this.zoom),e=(this.top-this.bottom)/(2*this.zoom),i=(this.right+this.left)/2,s=(this.top+this.bottom)/2,r=i-t,o=i+t,a=s+e,l=s-e;if(this.view!==null&&this.view.enabled){let c=(this.right-this.left)/this.view.fullWidth/this.zoom,h=(this.top-this.bottom)/this.view.fullHeight/this.zoom;r+=c*this.view.offsetX,o=r+c*this.view.width,a-=h*this.view.offsetY,l=a-h*this.view.height}this.projectionMatrix.makeOrthographic(r,o,a,l,this.near,this.far,this.coordinateSystem,this.reversedDepth),this.projectionMatrixInverse.copy(this.projectionMatrix).invert()}toJSON(t){let e=super.toJSON(t);return e.object.zoom=this.zoom,e.object.left=this.left,e.object.right=this.right,e.object.top=this.top,e.object.bottom=this.bottom,e.object.near=this.near,e.object.far=this.far,this.view!==null&&(e.object.view=Object.assign({},this.view)),e}},rh=class extends hl{constructor(){super(new us(-5,5,5,-5,.5,500)),this.isDirectionalLightShadow=!0}},qi=class extends Ro{constructor(t,e){super(t,e),this.isDirectionalLight=!0,this.type="DirectionalLight",this.position.copy(qe.DEFAULT_UP),this.updateMatrix(),this.target=new qe,this.shadow=new rh}dispose(){super.dispose(),this.shadow.dispose()}copy(t){return super.copy(t),this.target=t.target.clone(),this.shadow=t.shadow.clone(),this}toJSON(t){let e=super.toJSON(t);return e.object.shadow=this.shadow.toJSON(),e.object.target=this.target.uuid,e}};var cr=-90,hr=1,ul=class extends qe{constructor(t,e,i){super(),this.type="CubeCamera",this.renderTarget=i,this.coordinateSystem=null,this.activeMipmapLevel=0;let s=new an(cr,hr,t,e);s.layers=this.layers,this.add(s);let r=new an(cr,hr,t,e);r.layers=this.layers,this.add(r);let o=new an(cr,hr,t,e);o.layers=this.layers,this.add(o);let a=new an(cr,hr,t,e);a.layers=this.layers,this.add(a);let l=new an(cr,hr,t,e);l.layers=this.layers,this.add(l);let c=new an(cr,hr,t,e);c.layers=this.layers,this.add(c)}updateCoordinateSystem(){let t=this.coordinateSystem,e=this.children.concat(),[i,s,r,o,a,l]=e;for(let c of e)this.remove(c);if(t===ci)i.up.set(0,1,0),i.lookAt(1,0,0),s.up.set(0,1,0),s.lookAt(-1,0,0),r.up.set(0,0,-1),r.lookAt(0,1,0),o.up.set(0,0,1),o.lookAt(0,-1,0),a.up.set(0,1,0),a.lookAt(0,0,1),l.up.set(0,1,0),l.lookAt(0,0,-1);else if(t===pr)i.up.set(0,-1,0),i.lookAt(-1,0,0),s.up.set(0,-1,0),s.lookAt(1,0,0),r.up.set(0,0,1),r.lookAt(0,1,0),o.up.set(0,0,-1),o.lookAt(0,-1,0),a.up.set(0,-1,0),a.lookAt(0,0,1),l.up.set(0,-1,0),l.lookAt(0,0,-1);else throw new Error("THREE.CubeCamera.updateCoordinateSystem(): Invalid coordinate system: "+t);for(let c of e)this.add(c),c.updateMatrixWorld()}update(t,e){this.parent===null&&this.updateMatrixWorld();let{renderTarget:i,activeMipmapLevel:s}=this;this.coordinateSystem!==t.coordinateSystem&&(this.coordinateSystem=t.coordinateSystem,this.updateCoordinateSystem());let[r,o,a,l,c,h]=this.children,u=t.getRenderTarget(),d=t.getActiveCubeFace(),f=t.getActiveMipmapLevel(),p=t.xr.enabled;t.xr.enabled=!1;let _=i.texture.generateMipmaps;i.texture.generateMipmaps=!1;let m=!1;t.isWebGLRenderer===!0?m=t.state.buffers.depth.getReversed():m=t.reversedDepthBuffer,t.setRenderTarget(i,0,s),m&&t.autoClear===!1&&t.clearDepth(),t.render(e,r),t.setRenderTarget(i,1,s),m&&t.autoClear===!1&&t.clearDepth(),t.render(e,o),t.setRenderTarget(i,2,s),m&&t.autoClear===!1&&t.clearDepth(),t.render(e,a),t.setRenderTarget(i,3,s),m&&t.autoClear===!1&&t.clearDepth(),t.render(e,l),t.setRenderTarget(i,4,s),m&&t.autoClear===!1&&t.clearDepth(),t.render(e,c),i.texture.generateMipmaps=_,t.setRenderTarget(i,5,s),m&&t.autoClear===!1&&t.clearDepth(),t.render(e,h),t.setRenderTarget(u,d,f),t.xr.enabled=p,i.texture.needsPMREMUpdate=!0}},dl=class extends an{constructor(t=[]){super(),this.isArrayCamera=!0,this.isMultiViewCamera=!1,this.cameras=t}};var Nh="\\[\\]\\.:\\/",Q0=new RegExp("["+Nh+"]","g"),Fh="[^"+Nh+"]",tm="[^"+Nh.replace("\\.","")+"]",em=/((?:WC+[\/:])*)/.source.replace("WC",Fh),nm=/(WCOD+)?/.source.replace("WCOD",tm),im=/(?:\.(WC+)(?:\[(.+)\])?)?/.source.replace("WC",Fh),sm=/\.(WC+)(?:\[(.+)\])?/.source.replace("WC",Fh),rm=new RegExp("^"+em+nm+im+sm+"$"),om=["material","materials","bones","map"],oh=class{constructor(t,e,i){let s=i||Fe.parseTrackName(e);this._targetGroup=t,this._bindings=t.subscribe_(e,s)}getValue(t,e){this.bind();let i=this._targetGroup.nCachedObjects_,s=this._bindings[i];s!==void 0&&s.getValue(t,e)}setValue(t,e){let i=this._bindings;for(let s=this._targetGroup.nCachedObjects_,r=i.length;s!==r;++s)i[s].setValue(t,e)}bind(){let t=this._bindings;for(let e=this._targetGroup.nCachedObjects_,i=t.length;e!==i;++e)t[e].bind()}unbind(){let t=this._bindings;for(let e=this._targetGroup.nCachedObjects_,i=t.length;e!==i;++e)t[e].unbind()}},Fe=class n{constructor(t,e,i){this.path=e,this.parsedPath=i||n.parseTrackName(e),this.node=n.findNode(t,this.parsedPath.nodeName),this.rootNode=t,this.getValue=this._getValue_unbound,this.setValue=this._setValue_unbound}static create(t,e,i){return t&&t.isAnimationObjectGroup?new n.Composite(t,e,i):new n(t,e,i)}static sanitizeNodeName(t){return t.replace(/\s/g,"_").replace(Q0,"")}static parseTrackName(t){let e=rm.exec(t);if(e===null)throw new Error("THREE.PropertyBinding: Cannot parse trackName: "+t);let i={nodeName:e[2],objectName:e[3],objectIndex:e[4],propertyName:e[5],propertyIndex:e[6]},s=i.nodeName&&i.nodeName.lastIndexOf(".");if(s!==void 0&&s!==-1){let r=i.nodeName.substring(s+1);om.indexOf(r)!==-1&&(i.nodeName=i.nodeName.substring(0,s),i.objectName=r)}if(i.propertyName===null||i.propertyName.length===0)throw new Error("THREE.PropertyBinding: can not parse propertyName from trackName: "+t);return i}static findNode(t,e){if(e===void 0||e===""||e==="."||e===-1||e===t.name||e===t.uuid)return t;if(t.skeleton){let i=t.skeleton.getBoneByName(e);if(i!==void 0)return i}if(t.children){let i=function(r){for(let o=0;o<r.length;o++){let a=r[o];if(a.name===e||a.uuid===e)return a;let l=i(a.children);if(l)return l}return null},s=i(t.children);if(s)return s}return null}_getValue_unavailable(){}_setValue_unavailable(){}_getValue_direct(t,e){t[e]=this.targetObject[this.propertyName]}_getValue_array(t,e){let i=this.resolvedProperty;for(let s=0,r=i.length;s!==r;++s)t[e++]=i[s]}_getValue_arrayElement(t,e){t[e]=this.resolvedProperty[this.propertyIndex]}_getValue_toArray(t,e){this.resolvedProperty.toArray(t,e)}_setValue_direct(t,e){this.targetObject[this.propertyName]=t[e]}_setValue_direct_setNeedsUpdate(t,e){this.targetObject[this.propertyName]=t[e],this.targetObject.needsUpdate=!0}_setValue_direct_setMatrixWorldNeedsUpdate(t,e){this.targetObject[this.propertyName]=t[e],this.targetObject.matrixWorldNeedsUpdate=!0}_setValue_array(t,e){let i=this.resolvedProperty;for(let s=0,r=i.length;s!==r;++s)i[s]=t[e++]}_setValue_array_setNeedsUpdate(t,e){let i=this.resolvedProperty;for(let s=0,r=i.length;s!==r;++s)i[s]=t[e++];this.targetObject.needsUpdate=!0}_setValue_array_setMatrixWorldNeedsUpdate(t,e){let i=this.resolvedProperty;for(let s=0,r=i.length;s!==r;++s)i[s]=t[e++];this.targetObject.matrixWorldNeedsUpdate=!0}_setValue_arrayElement(t,e){this.resolvedProperty[this.propertyIndex]=t[e]}_setValue_arrayElement_setNeedsUpdate(t,e){this.resolvedProperty[this.propertyIndex]=t[e],this.targetObject.needsUpdate=!0}_setValue_arrayElement_setMatrixWorldNeedsUpdate(t,e){this.resolvedProperty[this.propertyIndex]=t[e],this.targetObject.matrixWorldNeedsUpdate=!0}_setValue_fromArray(t,e){this.resolvedProperty.fromArray(t,e)}_setValue_fromArray_setNeedsUpdate(t,e){this.resolvedProperty.fromArray(t,e),this.targetObject.needsUpdate=!0}_setValue_fromArray_setMatrixWorldNeedsUpdate(t,e){this.resolvedProperty.fromArray(t,e),this.targetObject.matrixWorldNeedsUpdate=!0}_getValue_unbound(t,e){this.bind(),this.getValue(t,e)}_setValue_unbound(t,e){this.bind(),this.setValue(t,e)}bind(){let t=this.node,e=this.parsedPath,i=e.objectName,s=e.propertyName,r=e.propertyIndex;if(t||(t=n.findNode(this.rootNode,e.nodeName),this.node=t),this.getValue=this._getValue_unavailable,this.setValue=this._setValue_unavailable,!t){Yt("PropertyBinding: No target node found for track: "+this.path+".");return}if(i){let c=e.objectIndex;switch(i){case"materials":if(!t.material){Jt("PropertyBinding: Can not bind to material as node does not have a material.",this);return}if(!t.material.materials){Jt("PropertyBinding: Can not bind to material.materials as node.material does not have a materials array.",this);return}t=t.material.materials;break;case"bones":if(!t.skeleton){Jt("PropertyBinding: Can not bind to bones as node does not have a skeleton.",this);return}t=t.skeleton.bones;for(let h=0;h<t.length;h++)if(t[h].name===c){c=h;break}break;case"map":if("map"in t){t=t.map;break}if(!t.material){Jt("PropertyBinding: Can not bind to material as node does not have a material.",this);return}if(!t.material.map){Jt("PropertyBinding: Can not bind to material.map as node.material does not have a map.",this);return}t=t.material.map;break;default:if(t[i]===void 0){Jt("PropertyBinding: Can not bind to objectName of node undefined.",this);return}t=t[i]}if(c!==void 0){if(t[c]===void 0){Jt("PropertyBinding: Trying to bind to objectIndex of objectName, but is undefined.",this,t);return}t=t[c]}}let o=t[s];if(o===void 0){let c=e.nodeName;Jt("PropertyBinding: Trying to update property for track: "+c+"."+s+" but it wasn't found.",t);return}let a=this.Versioning.None;this.targetObject=t,t.isMaterial===!0?a=this.Versioning.NeedsUpdate:t.isObject3D===!0&&(a=this.Versioning.MatrixWorldNeedsUpdate);let l=this.BindingType.Direct;if(r!==void 0){if(s==="morphTargetInfluences"){if(!t.geometry){Jt("PropertyBinding: Can not bind to morphTargetInfluences because node does not have a geometry.",this);return}if(!t.geometry.morphAttributes){Jt("PropertyBinding: Can not bind to morphTargetInfluences because node does not have a geometry.morphAttributes.",this);return}t.morphTargetDictionary[r]!==void 0&&(r=t.morphTargetDictionary[r])}l=this.BindingType.ArrayElement,this.resolvedProperty=o,this.propertyIndex=r}else o.fromArray!==void 0&&o.toArray!==void 0?(l=this.BindingType.HasFromToArray,this.resolvedProperty=o):Array.isArray(o)?(l=this.BindingType.EntireArray,this.resolvedProperty=o):this.propertyName=s;this.getValue=this.GetterByBindingType[l],this.setValue=this.SetterByBindingTypeAndVersioning[l][a]}unbind(){this.node=null,this.getValue=this._getValue_unbound,this.setValue=this._setValue_unbound}};Fe.Composite=oh;Fe.prototype.BindingType={Direct:0,EntireArray:1,ArrayElement:2,HasFromToArray:3};Fe.prototype.Versioning={None:0,NeedsUpdate:1,MatrixWorldNeedsUpdate:2};Fe.prototype.GetterByBindingType=[Fe.prototype._getValue_direct,Fe.prototype._getValue_array,Fe.prototype._getValue_arrayElement,Fe.prototype._getValue_toArray];Fe.prototype.SetterByBindingTypeAndVersioning=[[Fe.prototype._setValue_direct,Fe.prototype._setValue_direct_setNeedsUpdate,Fe.prototype._setValue_direct_setMatrixWorldNeedsUpdate],[Fe.prototype._setValue_array,Fe.prototype._setValue_array_setNeedsUpdate,Fe.prototype._setValue_array_setMatrixWorldNeedsUpdate],[Fe.prototype._setValue_arrayElement,Fe.prototype._setValue_arrayElement_setNeedsUpdate,Fe.prototype._setValue_arrayElement_setMatrixWorldNeedsUpdate],[Fe.prototype._setValue_fromArray,Fe.prototype._setValue_fromArray_setNeedsUpdate,Fe.prototype._setValue_fromArray_setMatrixWorldNeedsUpdate]];var uv=new Float32Array(1);var yd=new pe,Fs=class{constructor(t,e,i=0,s=1/0){this.ray=new ss(t,e),this.near=i,this.far=s,this.camera=null,this.layers=new yr,this.params={Mesh:{},Line:{threshold:1},LOD:{},Points:{threshold:1},Sprite:{}}}set(t,e){this.ray.set(t,e)}setFromCamera(t,e){e.isPerspectiveCamera?(this.ray.origin.setFromMatrixPosition(e.matrixWorld),this.ray.direction.set(t.x,t.y,.5).unproject(e).sub(this.ray.origin).normalize(),this.camera=e):e.isOrthographicCamera?(this.ray.origin.set(t.x,t.y,e.projectionMatrix.elements[14]).unproject(e),this.ray.direction.set(0,0,-1).transformDirection(e.matrixWorld),this.camera=e):Jt("Raycaster: Unsupported camera type: "+e.type)}setFromXRController(t){return yd.identity().extractRotation(t.matrixWorld),this.ray.origin.setFromMatrixPosition(t.matrixWorld),this.ray.direction.set(0,0,-1).applyMatrix4(yd),this}intersectObject(t,e=!0,i=[]){return ah(t,this,i,e),i.sort(vd),i}intersectObjects(t,e=!0,i=[]){for(let s=0,r=t.length;s<r;s++)ah(t[s],this,i,e);return i.sort(vd),i}};function vd(n,t){return n.distance-t.distance}function ah(n,t,e,i){let s=!0;if(n.layers.test(t.layers)&&n.raycast(t,e)===!1&&(s=!1),s===!0&&i===!0){let r=n.children;for(let o=0,a=r.length;o<a;o++)ah(r[o],t,e,!0)}}var ds=class{constructor(t=1,e=0,i=0){this.radius=t,this.phi=e,this.theta=i}set(t,e,i){return this.radius=t,this.phi=e,this.theta=i,this}copy(t){return this.radius=t.radius,this.phi=t.phi,this.theta=t.theta,this}makeSafe(){return this.phi=ne(this.phi,1e-6,Math.PI-1e-6),this}setFromVector3(t){return this.setFromCartesianCoords(t.x,t.y,t.z)}setFromCartesianCoords(t,e,i){return this.radius=Math.sqrt(t*t+e*e+i*i),this.radius===0?(this.theta=0,this.phi=0):(this.theta=Math.atan2(t,i),this.phi=Math.acos(ne(e/this.radius,-1,1))),this}clone(){return new this.constructor().copy(this)}};var lh=class n{static{n.prototype.isMatrix2=!0}constructor(t,e,i,s){this.elements=[1,0,0,1],t!==void 0&&this.set(t,e,i,s)}identity(){return this.set(1,0,0,1),this}fromArray(t,e=0){for(let i=0;i<4;i++)this.elements[i]=t[i+e];return this}set(t,e,i,s){let r=this.elements;return r[0]=t,r[2]=e,r[1]=i,r[3]=s,this}};var Po=class extends hi{constructor(t,e=null){super(),this.object=t,this.domElement=e,this.enabled=!0,this.state=-1,this.keys={},this.mouseButtons={LEFT:null,MIDDLE:null,RIGHT:null},this.touches={ONE:null,TWO:null}}connect(t){this.domElement!==null&&this.disconnect(),this.domElement=t}disconnect(){}dispose(){}update(){}};function Oh(n,t,e,i){let s=am(i);switch(e){case Rh:return n*t;case Nr:return n*t/s.components*s.byteLength;case yl:return n*t/s.components*s.byteLength;case xs:return n*t*2/s.components*s.byteLength;case vl:return n*t*2/s.components*s.byteLength;case Ch:return n*t*3/s.components*s.byteLength;case ei:return n*t*4/s.components*s.byteLength;case Ml:return n*t*4/s.components*s.byteLength;case Do:case Uo:return Math.floor((n+3)/4)*Math.floor((t+3)/4)*8;case No:case Fo:return Math.floor((n+3)/4)*Math.floor((t+3)/4)*16;case bl:case Tl:return Math.max(n,16)*Math.max(t,8)/4;case Sl:case El:return Math.max(n,8)*Math.max(t,8)/2;case wl:case Al:case Cl:case Pl:return Math.floor((n+3)/4)*Math.floor((t+3)/4)*8;case Rl:case Oo:case Il:return Math.floor((n+3)/4)*Math.floor((t+3)/4)*16;case Ll:return Math.floor((n+3)/4)*Math.floor((t+3)/4)*16;case Dl:return Math.floor((n+4)/5)*Math.floor((t+3)/4)*16;case Ul:return Math.floor((n+4)/5)*Math.floor((t+4)/5)*16;case Nl:return Math.floor((n+5)/6)*Math.floor((t+4)/5)*16;case Fl:return Math.floor((n+5)/6)*Math.floor((t+5)/6)*16;case Ol:return Math.floor((n+7)/8)*Math.floor((t+4)/5)*16;case Bl:return Math.floor((n+7)/8)*Math.floor((t+5)/6)*16;case zl:return Math.floor((n+7)/8)*Math.floor((t+7)/8)*16;case kl:return Math.floor((n+9)/10)*Math.floor((t+4)/5)*16;case Hl:return Math.floor((n+9)/10)*Math.floor((t+5)/6)*16;case Vl:return Math.floor((n+9)/10)*Math.floor((t+7)/8)*16;case Gl:return Math.floor((n+9)/10)*Math.floor((t+9)/10)*16;case Wl:return Math.floor((n+11)/12)*Math.floor((t+9)/10)*16;case Xl:return Math.floor((n+11)/12)*Math.floor((t+11)/12)*16;case ql:case Yl:case Zl:return Math.ceil(n/4)*Math.ceil(t/4)*16;case Jl:case $l:return Math.ceil(n/4)*Math.ceil(t/4)*8;case Bo:case Kl:return Math.ceil(n/4)*Math.ceil(t/4)*16}throw new Error(`Unable to determine texture byte length for ${e} format.`)}function am(n){switch(n){case zn:case Eh:return{byteLength:1,components:1};case Dr:case Th:case pi:return{byteLength:2,components:1};case _l:case xl:return{byteLength:2,components:4};case fi:case gl:case ti:return{byteLength:4,components:1};case wh:case Ah:return{byteLength:4,components:3}}throw new Error(`THREE.TextureUtils: Unknown texture type ${n}.`)}typeof __THREE_DEVTOOLS__<"u"&&__THREE_DEVTOOLS__.dispatchEvent(new CustomEvent("register",{detail:{revision:"186"}}));typeof window<"u"&&(window.__THREE__?Yt("WARNING: Multiple instances of Three.js being imported."):window.__THREE__="186");function Nf(){let n=null,t=!1,e=null,i=null;function s(r,o){i=n.requestAnimationFrame(s),e(r,o)}return{start:function(){t!==!0&&e!==null&&n!==null&&(i=n.requestAnimationFrame(s),t=!0)},stop:function(){n!==null&&n.cancelAnimationFrame(i),t=!1},setAnimationLoop:function(r){e=r},setContext:function(r){n=r}}}function pm(n){let t=new WeakMap;function e(a,l){let c=a.array,h=a.usage,u=c.byteLength,d=n.createBuffer();n.bindBuffer(l,d),n.bufferData(l,c,h),a.onUploadCallback();let f;if(c instanceof Float32Array)f=n.FLOAT;else if(typeof Float16Array<"u"&&c instanceof Float16Array)f=n.HALF_FLOAT;else if(c instanceof Uint16Array)a.isFloat16BufferAttribute?f=n.HALF_FLOAT:f=n.UNSIGNED_SHORT;else if(c instanceof Int16Array)f=n.SHORT;else if(c instanceof Uint32Array)f=n.UNSIGNED_INT;else if(c instanceof Int32Array)f=n.INT;else if(c instanceof Int8Array)f=n.BYTE;else if(c instanceof Uint8Array)f=n.UNSIGNED_BYTE;else if(c instanceof Uint8ClampedArray)f=n.UNSIGNED_BYTE;else throw new Error("THREE.WebGLAttributes: Unsupported buffer data format: "+c);return{buffer:d,type:f,bytesPerElement:c.BYTES_PER_ELEMENT,version:a.version,size:u}}function i(a,l,c){let h=l.array,u=l.updateRanges;if(n.bindBuffer(c,a),u.length===0)n.bufferSubData(c,0,h);else{u.sort((f,p)=>f.start-p.start);let d=0;for(let f=1;f<u.length;f++){let p=u[d],_=u[f];_.start<=p.start+p.count+1?p.count=Math.max(p.count,_.start+_.count-p.start):(++d,u[d]=_)}u.length=d+1;for(let f=0,p=u.length;f<p;f++){let _=u[f];n.bufferSubData(c,_.start*h.BYTES_PER_ELEMENT,h,_.start,_.count)}l.clearUpdateRanges()}l.onUploadCallback()}function s(a){return a.isInterleavedBufferAttribute&&(a=a.data),t.get(a)}function r(a){a.isInterleavedBufferAttribute&&(a=a.data);let l=t.get(a);l&&(n.deleteBuffer(l.buffer),t.delete(a))}function o(a,l){if(a.isInterleavedBufferAttribute&&(a=a.data),a.isGLBufferAttribute){let h=t.get(a);(!h||h.version<a.version)&&t.set(a,{buffer:a.buffer,type:a.type,bytesPerElement:a.elementSize,version:a.version});return}let c=t.get(a);if(c===void 0)t.set(a,e(a,l));else if(c.version<a.version){if(c.size!==a.array.byteLength)throw new Error("THREE.WebGLAttributes: The size of the buffer attribute's array buffer does not match the original size. Resizing buffer attributes is not supported.");i(c.buffer,a,l),c.version=a.version}}return{get:s,remove:r,update:o}}var mm=`#ifdef USE_ALPHAHASH
	if ( diffuseColor.a < getAlphaHashThreshold( vPosition ) ) discard;
#endif`,gm=`#ifdef USE_ALPHAHASH
	const float ALPHA_HASH_SCALE = 0.05;
	float hash2D( vec2 value ) {
		return fract( 1.0e4 * sin( 17.0 * value.x + 0.1 * value.y ) * ( 0.1 + abs( sin( 13.0 * value.y + value.x ) ) ) );
	}
	float hash3D( vec3 value ) {
		return hash2D( vec2( hash2D( value.xy ), value.z ) );
	}
	float getAlphaHashThreshold( vec3 position ) {
		float maxDeriv = max(
			length( dFdx( position.xyz ) ),
			length( dFdy( position.xyz ) )
		);
		float pixScale = 1.0 / ( ALPHA_HASH_SCALE * maxDeriv );
		vec2 pixScales = vec2(
			exp2( floor( log2( pixScale ) ) ),
			exp2( ceil( log2( pixScale ) ) )
		);
		vec2 alpha = vec2(
			hash3D( floor( pixScales.x * position.xyz ) ),
			hash3D( floor( pixScales.y * position.xyz ) )
		);
		float lerpFactor = fract( log2( pixScale ) );
		float x = ( 1.0 - lerpFactor ) * alpha.x + lerpFactor * alpha.y;
		float a = min( lerpFactor, 1.0 - lerpFactor );
		vec3 cases = vec3(
			x * x / ( 2.0 * a * ( 1.0 - a ) ),
			( x - 0.5 * a ) / ( 1.0 - a ),
			1.0 - ( ( 1.0 - x ) * ( 1.0 - x ) / ( 2.0 * a * ( 1.0 - a ) ) )
		);
		float threshold = ( x < ( 1.0 - a ) )
			? ( ( x < a ) ? cases.x : cases.y )
			: cases.z;
		return clamp( threshold , 1.0e-6, 1.0 );
	}
#endif`,_m=`#ifdef USE_ALPHAMAP
	diffuseColor.a *= texture2D( alphaMap, vAlphaMapUv ).g;
#endif`,xm=`#ifdef USE_ALPHAMAP
	uniform sampler2D alphaMap;
#endif`,ym=`#ifdef USE_ALPHATEST
	#ifdef ALPHA_TO_COVERAGE
	diffuseColor.a = smoothstep( alphaTest, alphaTest + fwidth( diffuseColor.a ), diffuseColor.a );
	if ( diffuseColor.a == 0.0 ) discard;
	#else
	if ( diffuseColor.a < alphaTest ) discard;
	#endif
#endif`,vm=`#ifdef USE_ALPHATEST
	uniform float alphaTest;
#endif`,Mm=`#ifdef USE_AOMAP
	float ambientOcclusion = ( texture2D( aoMap, vAoMapUv ).r - 1.0 ) * aoMapIntensity + 1.0;
	reflectedLight.indirectDiffuse *= ambientOcclusion;
	#if defined( USE_CLEARCOAT ) 
		clearcoatSpecularIndirect *= ambientOcclusion;
	#endif
	#if defined( USE_SHEEN ) 
		sheenSpecularIndirect *= ambientOcclusion;
	#endif
	#if defined( USE_ENVMAP ) && defined( STANDARD )
		float dotNV = saturate( dot( geometryNormal, geometryViewDir ) );
		reflectedLight.indirectSpecular *= computeSpecularOcclusion( dotNV, ambientOcclusion, material.roughness );
	#endif
#endif`,Sm=`#ifdef USE_AOMAP
	uniform sampler2D aoMap;
	uniform float aoMapIntensity;
#endif`,bm=`#ifdef USE_BATCHING
	#if ! defined( GL_ANGLE_multi_draw )
	#define gl_DrawID _gl_DrawID
	uniform int _gl_DrawID;
	#endif
	uniform highp sampler2D batchingTexture;
	uniform highp usampler2D batchingIdTexture;
	mat4 getBatchingMatrix( const in float i ) {
		int size = textureSize( batchingTexture, 0 ).x;
		int j = int( i ) * 4;
		int x = j % size;
		int y = j / size;
		vec4 v1 = texelFetch( batchingTexture, ivec2( x, y ), 0 );
		vec4 v2 = texelFetch( batchingTexture, ivec2( x + 1, y ), 0 );
		vec4 v3 = texelFetch( batchingTexture, ivec2( x + 2, y ), 0 );
		vec4 v4 = texelFetch( batchingTexture, ivec2( x + 3, y ), 0 );
		return mat4( v1, v2, v3, v4 );
	}
	float getIndirectIndex( const in int i ) {
		int size = textureSize( batchingIdTexture, 0 ).x;
		int x = i % size;
		int y = i / size;
		return float( texelFetch( batchingIdTexture, ivec2( x, y ), 0 ).r );
	}
#endif
#ifdef USE_BATCHING_COLOR
	uniform sampler2D batchingColorTexture;
	vec4 getBatchingColor( const in float i ) {
		int size = textureSize( batchingColorTexture, 0 ).x;
		int j = int( i );
		int x = j % size;
		int y = j / size;
		return texelFetch( batchingColorTexture, ivec2( x, y ), 0 );
	}
#endif`,Em=`#ifdef USE_BATCHING
	mat4 batchingMatrix = getBatchingMatrix( getIndirectIndex( gl_DrawID ) );
#endif`,Tm=`vec3 transformed = vec3( position );
#ifdef USE_ALPHAHASH
	vPosition = vec3( position );
#endif`,wm=`vec3 objectNormal = vec3( normal );
#ifdef USE_TANGENT
	vec3 objectTangent = vec3( tangent.xyz );
#endif`,Am=`float G_BlinnPhong_Implicit( ) {
	return 0.25;
}
float D_BlinnPhong( const in float shininess, const in float dotNH ) {
	return RECIPROCAL_PI * ( shininess * 0.5 + 1.0 ) * pow( dotNH, shininess );
}
vec3 BRDF_BlinnPhong( const in vec3 lightDir, const in vec3 viewDir, const in vec3 normal, const in vec3 specularColor, const in float shininess ) {
	vec3 halfDir = normalize( lightDir + viewDir );
	float dotNH = saturate( dot( normal, halfDir ) );
	float dotVH = saturate( dot( viewDir, halfDir ) );
	vec3 F = F_Schlick( specularColor, 1.0, dotVH );
	float G = G_BlinnPhong_Implicit( );
	float D = D_BlinnPhong( shininess, dotNH );
	return F * ( G * D );
} // validated`,Rm=`#ifdef USE_IRIDESCENCE
	const mat3 XYZ_TO_REC709 = mat3(
		 3.2404542, -0.9692660,  0.0556434,
		-1.5371385,  1.8760108, -0.2040259,
		-0.4985314,  0.0415560,  1.0572252
	);
	vec3 Fresnel0ToIor( vec3 fresnel0 ) {
		vec3 sqrtF0 = sqrt( fresnel0 );
		return ( vec3( 1.0 ) + sqrtF0 ) / ( vec3( 1.0 ) - sqrtF0 );
	}
	vec3 IorToFresnel0( vec3 transmittedIor, float incidentIor ) {
		return pow2( ( transmittedIor - vec3( incidentIor ) ) / ( transmittedIor + vec3( incidentIor ) ) );
	}
	float IorToFresnel0( float transmittedIor, float incidentIor ) {
		return pow2( ( transmittedIor - incidentIor ) / ( transmittedIor + incidentIor ));
	}
	vec3 evalSensitivity( float OPD, vec3 shift ) {
		float phase = 2.0 * PI * OPD * 1.0e-9;
		vec3 val = vec3( 5.4856e-13, 4.4201e-13, 5.2481e-13 );
		vec3 pos = vec3( 1.6810e+06, 1.7953e+06, 2.2084e+06 );
		vec3 var = vec3( 4.3278e+09, 9.3046e+09, 6.6121e+09 );
		vec3 xyz = val * sqrt( 2.0 * PI * var ) * cos( pos * phase + shift ) * exp( - pow2( phase ) * var );
		xyz.x += 9.7470e-14 * sqrt( 2.0 * PI * 4.5282e+09 ) * cos( 2.2399e+06 * phase + shift[ 0 ] ) * exp( - 4.5282e+09 * pow2( phase ) );
		xyz /= 1.0685e-7;
		vec3 rgb = XYZ_TO_REC709 * xyz;
		return rgb;
	}
	vec3 evalIridescence( float outsideIOR, float eta2, float cosTheta1, float thinFilmThickness, vec3 baseF0 ) {
		vec3 I;
		float iridescenceIOR = mix( outsideIOR, eta2, smoothstep( 0.0, 0.03, thinFilmThickness ) );
		float sinTheta2Sq = pow2( outsideIOR / iridescenceIOR ) * ( 1.0 - pow2( cosTheta1 ) );
		float cosTheta2Sq = 1.0 - sinTheta2Sq;
		if ( cosTheta2Sq < 0.0 ) {
			return vec3( 1.0 );
		}
		float cosTheta2 = sqrt( cosTheta2Sq );
		float R0 = IorToFresnel0( iridescenceIOR, outsideIOR );
		float R12 = F_Schlick( R0, 1.0, cosTheta1 );
		float T121 = 1.0 - R12;
		float phi12 = 0.0;
		if ( iridescenceIOR < outsideIOR ) phi12 = PI;
		float phi21 = PI - phi12;
		vec3 baseIOR = Fresnel0ToIor( clamp( baseF0, 0.0, 0.9999 ) );		vec3 R1 = IorToFresnel0( baseIOR, iridescenceIOR );
		vec3 R23 = F_Schlick( R1, 1.0, cosTheta2 );
		vec3 phi23 = vec3( 0.0 );
		if ( baseIOR[ 0 ] < iridescenceIOR ) phi23[ 0 ] = PI;
		if ( baseIOR[ 1 ] < iridescenceIOR ) phi23[ 1 ] = PI;
		if ( baseIOR[ 2 ] < iridescenceIOR ) phi23[ 2 ] = PI;
		float OPD = 2.0 * iridescenceIOR * thinFilmThickness * cosTheta2;
		vec3 phi = vec3( phi21 ) + phi23;
		vec3 R123 = clamp( R12 * R23, 1e-5, 0.9999 );
		vec3 r123 = sqrt( R123 );
		vec3 Rs = pow2( T121 ) * R23 / ( vec3( 1.0 ) - R123 );
		vec3 C0 = R12 + Rs;
		I = C0;
		vec3 Cm = Rs - T121;
		for ( int m = 1; m <= 2; ++ m ) {
			Cm *= r123;
			vec3 Sm = 2.0 * evalSensitivity( float( m ) * OPD, float( m ) * phi );
			I += Cm * Sm;
		}
		return max( I, vec3( 0.0 ) );
	}
#endif`,Cm=`#ifdef USE_BUMPMAP
	uniform sampler2D bumpMap;
	uniform float bumpScale;
	vec2 dHdxy_fwd() {
		vec2 dSTdx = dFdx( vBumpMapUv );
		vec2 dSTdy = dFdy( vBumpMapUv );
		float Hll = bumpScale * texture2D( bumpMap, vBumpMapUv ).x;
		float dBx = bumpScale * texture2D( bumpMap, vBumpMapUv + dSTdx ).x - Hll;
		float dBy = bumpScale * texture2D( bumpMap, vBumpMapUv + dSTdy ).x - Hll;
		return vec2( dBx, dBy );
	}
	vec3 perturbNormalArb( vec3 surf_pos, vec3 surf_norm, vec2 dHdxy, float faceDirection ) {
		vec3 vSigmaX = normalize( dFdx( surf_pos.xyz ) );
		vec3 vSigmaY = normalize( dFdy( surf_pos.xyz ) );
		vec3 vN = surf_norm;
		vec3 R1 = cross( vSigmaY, vN );
		vec3 R2 = cross( vN, vSigmaX );
		float fDet = dot( vSigmaX, R1 ) * faceDirection;
		vec3 vGrad = sign( fDet ) * ( dHdxy.x * R1 + dHdxy.y * R2 );
		return normalize( abs( fDet ) * surf_norm - vGrad );
	}
#endif`,Pm=`#if NUM_CLIPPING_PLANES > 0
	vec4 plane;
	#ifdef ALPHA_TO_COVERAGE
		float distanceToPlane, distanceGradient;
		float clipOpacity = 1.0;
		#pragma unroll_loop_start
		for ( int i = 0; i < UNION_CLIPPING_PLANES; i ++ ) {
			plane = clippingPlanes[ i ];
			distanceToPlane = - dot( vClipPosition, plane.xyz ) + plane.w;
			distanceGradient = fwidth( distanceToPlane ) / 2.0;
			clipOpacity *= smoothstep( - distanceGradient, distanceGradient, distanceToPlane );
			if ( clipOpacity == 0.0 ) discard;
		}
		#pragma unroll_loop_end
		#if UNION_CLIPPING_PLANES < NUM_CLIPPING_PLANES
			float unionClipOpacity = 1.0;
			#pragma unroll_loop_start
			for ( int i = UNION_CLIPPING_PLANES; i < NUM_CLIPPING_PLANES; i ++ ) {
				plane = clippingPlanes[ i ];
				distanceToPlane = - dot( vClipPosition, plane.xyz ) + plane.w;
				distanceGradient = fwidth( distanceToPlane ) / 2.0;
				unionClipOpacity *= 1.0 - smoothstep( - distanceGradient, distanceGradient, distanceToPlane );
			}
			#pragma unroll_loop_end
			clipOpacity *= 1.0 - unionClipOpacity;
		#endif
		diffuseColor.a *= clipOpacity;
		if ( diffuseColor.a == 0.0 ) discard;
	#else
		#pragma unroll_loop_start
		for ( int i = 0; i < UNION_CLIPPING_PLANES; i ++ ) {
			plane = clippingPlanes[ i ];
			if ( dot( vClipPosition, plane.xyz ) > plane.w ) discard;
		}
		#pragma unroll_loop_end
		#if UNION_CLIPPING_PLANES < NUM_CLIPPING_PLANES
			bool clipped = true;
			#pragma unroll_loop_start
			for ( int i = UNION_CLIPPING_PLANES; i < NUM_CLIPPING_PLANES; i ++ ) {
				plane = clippingPlanes[ i ];
				clipped = ( dot( vClipPosition, plane.xyz ) > plane.w ) && clipped;
			}
			#pragma unroll_loop_end
			if ( clipped ) discard;
		#endif
	#endif
#endif`,Im=`#if NUM_CLIPPING_PLANES > 0
	varying vec3 vClipPosition;
	uniform vec4 clippingPlanes[ NUM_CLIPPING_PLANES ];
#endif`,Lm=`#if NUM_CLIPPING_PLANES > 0
	varying vec3 vClipPosition;
#endif`,Dm=`#if NUM_CLIPPING_PLANES > 0
	vClipPosition = - mvPosition.xyz;
#endif`,Um=`#if defined( USE_COLOR ) || defined( USE_COLOR_ALPHA )
	diffuseColor *= vColor;
#endif`,Nm=`#if defined( USE_COLOR ) || defined( USE_COLOR_ALPHA )
	varying vec4 vColor;
#endif`,Fm=`#if defined( USE_COLOR ) || defined( USE_COLOR_ALPHA ) || defined( USE_INSTANCING_COLOR ) || defined( USE_BATCHING_COLOR )
	varying vec4 vColor;
#endif`,Om=`#if defined( USE_COLOR ) || defined( USE_COLOR_ALPHA ) || defined( USE_INSTANCING_COLOR ) || defined( USE_BATCHING_COLOR )
	vColor = vec4( 1.0 );
#endif
#ifdef USE_COLOR_ALPHA
	vColor *= color;
#elif defined( USE_COLOR )
	vColor.rgb *= color;
#endif
#ifdef USE_INSTANCING_COLOR
	vColor.rgb *= instanceColor.rgb;
#endif
#ifdef USE_BATCHING_COLOR
	vColor *= getBatchingColor( getIndirectIndex( gl_DrawID ) );
#endif`,Bm=`#define PI 3.141592653589793
#define PI2 6.283185307179586
#define PI_HALF 1.5707963267948966
#define RECIPROCAL_PI 0.3183098861837907
#define RECIPROCAL_PI2 0.15915494309189535
#define EPSILON 1e-6
#ifndef saturate
#define saturate( a ) clamp( a, 0.0, 1.0 )
#endif
#define whiteComplement( a ) ( 1.0 - saturate( a ) )
float pow2( const in float x ) { return x*x; }
vec3 pow2( const in vec3 x ) { return x*x; }
float pow3( const in float x ) { return x*x*x; }
float pow4( const in float x ) { float x2 = x*x; return x2*x2; }
float max3( const in vec3 v ) { return max( max( v.x, v.y ), v.z ); }
float average( const in vec3 v ) { return dot( v, vec3( 0.3333333 ) ); }
highp float rand( const in vec2 uv ) {
	const highp float a = 12.9898, b = 78.233, c = 43758.5453;
	highp float dt = dot( uv.xy, vec2( a,b ) ), sn = mod( dt, PI );
	return fract( sin( sn ) * c );
}
#ifdef HIGH_PRECISION
	float precisionSafeLength( vec3 v ) { return length( v ); }
#else
	float precisionSafeLength( vec3 v ) {
		float maxComponent = max3( abs( v ) );
		return length( v / maxComponent ) * maxComponent;
	}
#endif
struct IncidentLight {
	vec3 color;
	vec3 direction;
	bool visible;
};
struct ReflectedLight {
	vec3 directDiffuse;
	vec3 directSpecular;
	vec3 indirectDiffuse;
	vec3 indirectSpecular;
};
#ifdef USE_ALPHAHASH
	varying vec3 vPosition;
#endif
vec3 transformDirection( in vec3 dir, in mat4 matrix ) {
	return normalize( ( matrix * vec4( dir, 0.0 ) ).xyz );
}
#define inverseTransformDirection transformDirectionByInverseViewMatrix
vec3 transformNormalByInverseViewMatrix( in vec3 normal, in mat4 viewMatrix ) {
	return normalize( ( vec4( normal, 0.0 ) * viewMatrix ).xyz );
}
vec3 transformDirectionByInverseViewMatrix( in vec3 dir, in mat4 viewMatrix ) {
	return normalize( ( vec4( dir, 0.0 ) * viewMatrix ).xyz );
}
bool isPerspectiveMatrix( mat4 m ) {
	return m[ 2 ][ 3 ] == - 1.0;
}
vec2 equirectUv( in vec3 dir ) {
	float u = atan( dir.z, dir.x ) * RECIPROCAL_PI2 + 0.5;
	float v = asin( clamp( dir.y, - 1.0, 1.0 ) ) * RECIPROCAL_PI + 0.5;
	return vec2( u, v );
}
vec3 BRDF_Lambert( const in vec3 diffuseColor ) {
	return RECIPROCAL_PI * diffuseColor;
}
vec3 F_Schlick( const in vec3 f0, const in float f90, const in float dotVH ) {
	float fresnel = exp2( ( - 5.55473 * dotVH - 6.98316 ) * dotVH );
	return f0 * ( 1.0 - fresnel ) + ( f90 * fresnel );
}
float F_Schlick( const in float f0, const in float f90, const in float dotVH ) {
	float fresnel = exp2( ( - 5.55473 * dotVH - 6.98316 ) * dotVH );
	return f0 * ( 1.0 - fresnel ) + ( f90 * fresnel );
} // validated`,zm=`#ifdef ENVMAP_TYPE_CUBE_UV
	#define cubeUV_minMipLevel 4.0
	#define cubeUV_minTileSize 16.0
	float getFace( vec3 direction ) {
		vec3 absDirection = abs( direction );
		float face = - 1.0;
		if ( absDirection.x > absDirection.z ) {
			if ( absDirection.x > absDirection.y )
				face = direction.x > 0.0 ? 0.0 : 3.0;
			else
				face = direction.y > 0.0 ? 1.0 : 4.0;
		} else {
			if ( absDirection.z > absDirection.y )
				face = direction.z > 0.0 ? 2.0 : 5.0;
			else
				face = direction.y > 0.0 ? 1.0 : 4.0;
		}
		return face;
	}
	vec2 getUV( vec3 direction, float face ) {
		vec2 uv;
		if ( face == 0.0 ) {
			uv = vec2( direction.z, direction.y ) / abs( direction.x );
		} else if ( face == 1.0 ) {
			uv = vec2( - direction.x, - direction.z ) / abs( direction.y );
		} else if ( face == 2.0 ) {
			uv = vec2( - direction.x, direction.y ) / abs( direction.z );
		} else if ( face == 3.0 ) {
			uv = vec2( - direction.z, direction.y ) / abs( direction.x );
		} else if ( face == 4.0 ) {
			uv = vec2( - direction.x, direction.z ) / abs( direction.y );
		} else {
			uv = vec2( direction.x, direction.y ) / abs( direction.z );
		}
		return 0.5 * ( uv + 1.0 );
	}
	vec3 bilinearCubeUV( sampler2D envMap, vec3 direction, float mipInt ) {
		float face = getFace( direction );
		float filterInt = max( cubeUV_minMipLevel - mipInt, 0.0 );
		mipInt = max( mipInt, cubeUV_minMipLevel );
		float faceSize = exp2( mipInt );
		highp vec2 uv = getUV( direction, face ) * ( faceSize - 2.0 ) + 1.0;
		if ( face > 2.0 ) {
			uv.y += faceSize;
			face -= 3.0;
		}
		uv.x += face * faceSize;
		uv.x += filterInt * 3.0 * cubeUV_minTileSize;
		uv.y += 4.0 * ( exp2( CUBEUV_MAX_MIP ) - faceSize );
		uv.x *= CUBEUV_TEXEL_WIDTH;
		uv.y *= CUBEUV_TEXEL_HEIGHT;
		#ifdef texture2DGradEXT
			return texture2DGradEXT( envMap, uv, vec2( 0.0 ), vec2( 0.0 ) ).rgb;
		#else
			return texture2D( envMap, uv ).rgb;
		#endif
	}
	#define cubeUV_r0 1.0
	#define cubeUV_m0 - 2.0
	#define cubeUV_r1 0.8
	#define cubeUV_m1 - 1.0
	#define cubeUV_r4 0.4
	#define cubeUV_m4 2.0
	#define cubeUV_r5 0.305
	#define cubeUV_m5 3.0
	#define cubeUV_r6 0.21
	#define cubeUV_m6 4.0
	float roughnessToMip( float roughness ) {
		float mip = 0.0;
		if ( roughness >= cubeUV_r1 ) {
			mip = ( cubeUV_r0 - roughness ) * ( cubeUV_m1 - cubeUV_m0 ) / ( cubeUV_r0 - cubeUV_r1 ) + cubeUV_m0;
		} else if ( roughness >= cubeUV_r4 ) {
			mip = ( cubeUV_r1 - roughness ) * ( cubeUV_m4 - cubeUV_m1 ) / ( cubeUV_r1 - cubeUV_r4 ) + cubeUV_m1;
		} else if ( roughness >= cubeUV_r5 ) {
			mip = ( cubeUV_r4 - roughness ) * ( cubeUV_m5 - cubeUV_m4 ) / ( cubeUV_r4 - cubeUV_r5 ) + cubeUV_m4;
		} else if ( roughness >= cubeUV_r6 ) {
			mip = ( cubeUV_r5 - roughness ) * ( cubeUV_m6 - cubeUV_m5 ) / ( cubeUV_r5 - cubeUV_r6 ) + cubeUV_m5;
		} else {
			mip = - 2.0 * log2( 1.16 * roughness );		}
		return mip;
	}
	vec4 textureCubeUV( sampler2D envMap, vec3 sampleDir, float roughness ) {
		float mip = clamp( roughnessToMip( roughness ), cubeUV_m0, CUBEUV_MAX_MIP );
		float mipF = fract( mip );
		float mipInt = floor( mip );
		vec3 color0 = bilinearCubeUV( envMap, sampleDir, mipInt );
		if ( mipF == 0.0 ) {
			return vec4( color0, 1.0 );
		} else {
			vec3 color1 = bilinearCubeUV( envMap, sampleDir, mipInt + 1.0 );
			return vec4( mix( color0, color1, mipF ), 1.0 );
		}
	}
#endif`,km=`vec3 transformedNormal = objectNormal;
#ifdef USE_TANGENT
	vec3 transformedTangent = objectTangent;
#endif
#ifdef USE_BATCHING
	mat3 bm = mat3( batchingMatrix );
	transformedNormal /= vec3( dot( bm[ 0 ], bm[ 0 ] ), dot( bm[ 1 ], bm[ 1 ] ), dot( bm[ 2 ], bm[ 2 ] ) );
	transformedNormal = bm * transformedNormal;
	#ifdef USE_TANGENT
		transformedTangent = bm * transformedTangent;
	#endif
#endif
#ifdef USE_INSTANCING
	mat3 im = mat3( instanceMatrix );
	transformedNormal /= vec3( dot( im[ 0 ], im[ 0 ] ), dot( im[ 1 ], im[ 1 ] ), dot( im[ 2 ], im[ 2 ] ) );
	transformedNormal = im * transformedNormal;
	#ifdef USE_TANGENT
		transformedTangent = im * transformedTangent;
	#endif
#endif
transformedNormal = normalMatrix * transformedNormal;
#ifdef FLIP_SIDED
	transformedNormal = - transformedNormal;
#endif
#ifdef USE_TANGENT
	transformedTangent = ( modelViewMatrix * vec4( transformedTangent, 0.0 ) ).xyz;
#endif`,Hm=`#ifdef USE_DISPLACEMENTMAP
	uniform sampler2D displacementMap;
	uniform float displacementScale;
	uniform float displacementBias;
#endif`,Vm=`#ifdef USE_DISPLACEMENTMAP
	transformed += normalize( objectNormal ) * ( texture2D( displacementMap, vDisplacementMapUv ).x * displacementScale + displacementBias );
#endif`,Gm=`#ifdef USE_EMISSIVEMAP
	vec4 emissiveColor = texture2D( emissiveMap, vEmissiveMapUv );
	#ifdef DECODE_VIDEO_TEXTURE_EMISSIVE
		emissiveColor = sRGBTransferEOTF( emissiveColor );
	#endif
	totalEmissiveRadiance *= emissiveColor.rgb;
#endif`,Wm=`#ifdef USE_EMISSIVEMAP
	uniform sampler2D emissiveMap;
#endif`,Xm="gl_FragColor = linearToOutputTexel( gl_FragColor );",qm=`vec4 LinearTransferOETF( in vec4 value ) {
	return value;
}
vec4 sRGBTransferEOTF( in vec4 value ) {
	return vec4( mix( pow( value.rgb * 0.9478672986 + vec3( 0.0521327014 ), vec3( 2.4 ) ), value.rgb * 0.0773993808, vec3( lessThanEqual( value.rgb, vec3( 0.04045 ) ) ) ), value.a );
}
vec4 sRGBTransferOETF( in vec4 value ) {
	return vec4( mix( pow( value.rgb, vec3( 0.41666 ) ) * 1.055 - vec3( 0.055 ), value.rgb * 12.92, vec3( lessThanEqual( value.rgb, vec3( 0.0031308 ) ) ) ), value.a );
}`,Ym=`#ifdef USE_ENVMAP
	#ifdef ENV_WORLDPOS
		vec3 cameraToFrag;
		if ( isOrthographic ) {
			cameraToFrag = normalize( vec3( - viewMatrix[ 0 ][ 2 ], - viewMatrix[ 1 ][ 2 ], - viewMatrix[ 2 ][ 2 ] ) );
		} else {
			cameraToFrag = normalize( vWorldPosition - cameraPosition );
		}
		vec3 worldNormal = transformNormalByInverseViewMatrix( normal, viewMatrix );
		#ifdef ENVMAP_MODE_REFLECTION
			vec3 reflectVec = reflect( cameraToFrag, worldNormal );
		#else
			vec3 reflectVec = refract( cameraToFrag, worldNormal, refractionRatio );
		#endif
	#else
		vec3 reflectVec = vReflect;
	#endif
	#ifdef ENVMAP_TYPE_CUBE
		vec4 envColor = textureCube( envMap, envMapRotation * reflectVec );
		#ifdef ENVMAP_BLENDING_MULTIPLY
			outgoingLight = mix( outgoingLight, outgoingLight * envColor.xyz, specularStrength * reflectivity );
		#elif defined( ENVMAP_BLENDING_MIX )
			outgoingLight = mix( outgoingLight, envColor.xyz, specularStrength * reflectivity );
		#elif defined( ENVMAP_BLENDING_ADD )
			outgoingLight += envColor.xyz * specularStrength * reflectivity;
		#endif
	#endif
#endif`,Zm=`#ifdef USE_ENVMAP
	uniform float envMapIntensity;
	uniform mat3 envMapRotation;
	#ifdef ENVMAP_TYPE_CUBE
		uniform samplerCube envMap;
	#else
		uniform sampler2D envMap;
	#endif
#endif`,Jm=`#ifdef USE_ENVMAP
	uniform float reflectivity;
	#if defined( USE_BUMPMAP ) || defined( USE_NORMALMAP ) || defined( PHONG ) || defined( LAMBERT )
		#define ENV_WORLDPOS
	#endif
	#ifdef ENV_WORLDPOS
		varying vec3 vWorldPosition;
		uniform float refractionRatio;
	#else
		varying vec3 vReflect;
	#endif
#endif`,$m=`#ifdef USE_ENVMAP
	#if defined( USE_BUMPMAP ) || defined( USE_NORMALMAP ) || defined( PHONG ) || defined( LAMBERT )
		#define ENV_WORLDPOS
	#endif
	#ifdef ENV_WORLDPOS
		
		varying vec3 vWorldPosition;
	#else
		varying vec3 vReflect;
		uniform float refractionRatio;
	#endif
#endif`,Km=`#ifdef USE_ENVMAP
	#ifdef ENV_WORLDPOS
		vWorldPosition = worldPosition.xyz;
	#else
		vec3 cameraToVertex;
		if ( isOrthographic ) {
			cameraToVertex = normalize( vec3( - viewMatrix[ 0 ][ 2 ], - viewMatrix[ 1 ][ 2 ], - viewMatrix[ 2 ][ 2 ] ) );
		} else {
			cameraToVertex = normalize( worldPosition.xyz - cameraPosition );
		}
		vec3 worldNormal = transformNormalByInverseViewMatrix( transformedNormal, viewMatrix );
		#ifdef ENVMAP_MODE_REFLECTION
			vReflect = reflect( cameraToVertex, worldNormal );
		#else
			vReflect = refract( cameraToVertex, worldNormal, refractionRatio );
		#endif
	#endif
#endif`,jm=`#ifdef USE_FOG
	vFogDepth = - mvPosition.z;
#endif`,Qm=`#ifdef USE_FOG
	varying float vFogDepth;
#endif`,tg=`#ifdef USE_FOG
	#ifdef FOG_EXP2
		float fogFactor = 1.0 - exp( - fogDensity * fogDensity * vFogDepth * vFogDepth );
	#else
		float fogFactor = smoothstep( fogNear, fogFar, vFogDepth );
	#endif
	gl_FragColor.rgb = mix( gl_FragColor.rgb, fogColor, fogFactor );
#endif`,eg=`#ifdef USE_FOG
	uniform vec3 fogColor;
	varying float vFogDepth;
	#ifdef FOG_EXP2
		uniform float fogDensity;
	#else
		uniform float fogNear;
		uniform float fogFar;
	#endif
#endif`,ng=`#ifdef USE_GRADIENTMAP
	uniform sampler2D gradientMap;
#endif
vec3 getGradientIrradiance( vec3 normal, vec3 lightDirection ) {
	float dotNL = dot( normal, lightDirection );
	vec2 coord = vec2( dotNL * 0.5 + 0.5, 0.0 );
	#ifdef USE_GRADIENTMAP
		return vec3( texture2D( gradientMap, coord ).r );
	#else
		vec2 fw = fwidth( coord ) * 0.5;
		return mix( vec3( 0.7 ), vec3( 1.0 ), smoothstep( 0.7 - fw.x, 0.7 + fw.x, coord.x ) );
	#endif
}`,ig=`#ifdef USE_LIGHTMAP
	uniform sampler2D lightMap;
	uniform float lightMapIntensity;
#endif`,sg=`LambertMaterial material;
material.diffuseColor = diffuseColor.rgb;
material.specularStrength = specularStrength;`,rg=`varying vec3 vViewPosition;
struct LambertMaterial {
	vec3 diffuseColor;
	float specularStrength;
};
void RE_Direct_Lambert( const in IncidentLight directLight, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in LambertMaterial material, inout ReflectedLight reflectedLight ) {
	float dotNL = saturate( dot( geometryNormal, directLight.direction ) );
	vec3 irradiance = dotNL * directLight.color;
	reflectedLight.directDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );
}
void RE_IndirectDiffuse_Lambert( const in vec3 irradiance, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in LambertMaterial material, inout ReflectedLight reflectedLight ) {
	reflectedLight.indirectDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );
}
#define RE_Direct				RE_Direct_Lambert
#define RE_IndirectDiffuse		RE_IndirectDiffuse_Lambert`,og=`uniform bool receiveShadow;
uniform vec3 ambientLightColor;
#if defined( USE_LIGHT_PROBES )
	uniform vec3 lightProbe[ 9 ];
#endif
vec3 shGetIrradianceAt( in vec3 normal, in vec3 shCoefficients[ 9 ] ) {
	float x = normal.x, y = normal.y, z = normal.z;
	vec3 result = shCoefficients[ 0 ] * 0.886227;
	result += shCoefficients[ 1 ] * 2.0 * 0.511664 * y;
	result += shCoefficients[ 2 ] * 2.0 * 0.511664 * z;
	result += shCoefficients[ 3 ] * 2.0 * 0.511664 * x;
	result += shCoefficients[ 4 ] * 2.0 * 0.429043 * x * y;
	result += shCoefficients[ 5 ] * 2.0 * 0.429043 * y * z;
	result += shCoefficients[ 6 ] * ( 0.743125 * z * z - 0.247708 );
	result += shCoefficients[ 7 ] * 2.0 * 0.429043 * x * z;
	result += shCoefficients[ 8 ] * 0.429043 * ( x * x - y * y );
	return result;
}
vec3 getLightProbeIrradiance( const in vec3 lightProbe[ 9 ], const in vec3 normal ) {
	vec3 worldNormal = transformNormalByInverseViewMatrix( normal, viewMatrix );
	vec3 irradiance = shGetIrradianceAt( worldNormal, lightProbe );
	return irradiance;
}
vec3 getAmbientLightIrradiance( const in vec3 ambientLightColor ) {
	vec3 irradiance = ambientLightColor;
	return irradiance;
}
float getDistanceAttenuation( const in float lightDistance, const in float cutoffDistance, const in float decayExponent ) {
	float distanceFalloff = 1.0 / max( pow( lightDistance, decayExponent ), 0.01 );
	if ( cutoffDistance > 0.0 ) {
		distanceFalloff *= pow2( saturate( 1.0 - pow4( lightDistance / cutoffDistance ) ) );
	}
	return distanceFalloff;
}
float getSpotAttenuation( const in float coneCosine, const in float penumbraCosine, const in float angleCosine ) {
	return smoothstep( coneCosine, penumbraCosine, angleCosine );
}
#if NUM_SUN_LIGHTS > 0
	struct SunLight {
		vec3 direction;
		vec3 color;
	};
	uniform SunLight sunLights[ NUM_SUN_LIGHTS ];
	void getSunLightInfo( const in SunLight sunLight, out IncidentLight light ) {
		light.color = sunLight.color;
		light.direction = sunLight.direction;
		light.visible = true;
	}
#endif
#if NUM_DIR_LIGHTS > 0
	struct DirectionalLight {
		vec3 direction;
		vec3 color;
	};
	uniform DirectionalLight directionalLights[ NUM_DIR_LIGHTS ];
	void getDirectionalLightInfo( const in DirectionalLight directionalLight, out IncidentLight light ) {
		light.color = directionalLight.color;
		light.direction = directionalLight.direction;
		light.visible = true;
	}
#endif
#if NUM_POINT_LIGHTS > 0
	struct PointLight {
		vec3 position;
		vec3 color;
		float distance;
		float decay;
	};
	uniform PointLight pointLights[ NUM_POINT_LIGHTS ];
	void getPointLightInfo( const in PointLight pointLight, const in vec3 geometryPosition, out IncidentLight light ) {
		vec3 lVector = pointLight.position - geometryPosition;
		light.direction = normalize( lVector );
		float lightDistance = length( lVector );
		light.color = pointLight.color;
		light.color *= getDistanceAttenuation( lightDistance, pointLight.distance, pointLight.decay );
		light.visible = ( light.color != vec3( 0.0 ) );
	}
#endif
#if NUM_SPOT_LIGHTS > 0
	struct SpotLight {
		vec3 position;
		vec3 direction;
		vec3 color;
		float distance;
		float decay;
		float coneCos;
		float penumbraCos;
	};
	uniform SpotLight spotLights[ NUM_SPOT_LIGHTS ];
	void getSpotLightInfo( const in SpotLight spotLight, const in vec3 geometryPosition, out IncidentLight light ) {
		vec3 lVector = spotLight.position - geometryPosition;
		light.direction = normalize( lVector );
		float angleCos = dot( light.direction, spotLight.direction );
		float spotAttenuation = getSpotAttenuation( spotLight.coneCos, spotLight.penumbraCos, angleCos );
		if ( spotAttenuation > 0.0 ) {
			float lightDistance = length( lVector );
			light.color = spotLight.color * spotAttenuation;
			light.color *= getDistanceAttenuation( lightDistance, spotLight.distance, spotLight.decay );
			light.visible = ( light.color != vec3( 0.0 ) );
		} else {
			light.color = vec3( 0.0 );
			light.visible = false;
		}
	}
#endif
#if NUM_RECT_AREA_LIGHTS > 0
	struct RectAreaLight {
		vec3 color;
		vec3 position;
		vec3 halfWidth;
		vec3 halfHeight;
	};
	uniform sampler2D ltc_1;	uniform sampler2D ltc_2;
	uniform RectAreaLight rectAreaLights[ NUM_RECT_AREA_LIGHTS ];
#endif
#if NUM_HEMI_LIGHTS > 0
	struct HemisphereLight {
		vec3 direction;
		vec3 skyColor;
		vec3 groundColor;
	};
	uniform HemisphereLight hemisphereLights[ NUM_HEMI_LIGHTS ];
	vec3 getHemisphereLightIrradiance( const in HemisphereLight hemiLight, const in vec3 normal ) {
		float dotNL = dot( normal, hemiLight.direction );
		float hemiDiffuseWeight = 0.5 * dotNL + 0.5;
		vec3 irradiance = mix( hemiLight.groundColor, hemiLight.skyColor, hemiDiffuseWeight );
		return irradiance;
	}
#endif
#include <lightprobes_pars_fragment>`,ag=`#ifdef USE_ENVMAP
	vec3 getIBLIrradiance( const in vec3 normal ) {
		#ifdef ENVMAP_TYPE_CUBE_UV
			vec3 worldNormal = transformNormalByInverseViewMatrix( normal, viewMatrix );
			vec4 envMapColor = textureCubeUV( envMap, envMapRotation * worldNormal, 1.0 );
			return PI * envMapColor.rgb * envMapIntensity;
		#else
			return vec3( 0.0 );
		#endif
	}
	vec3 getIBLRadiance( const in vec3 viewDir, const in vec3 normal, const in float roughness ) {
		#ifdef ENVMAP_TYPE_CUBE_UV
			vec3 reflectVec = reflect( - viewDir, normal );
			reflectVec = normalize( mix( reflectVec, normal, pow4( roughness ) ) );
			reflectVec = transformDirectionByInverseViewMatrix( reflectVec, viewMatrix );
			vec4 envMapColor = textureCubeUV( envMap, envMapRotation * reflectVec, roughness );
			return envMapColor.rgb * envMapIntensity;
		#else
			return vec3( 0.0 );
		#endif
	}
	#ifdef USE_RETROREFLECTION
		vec3 getIBLRetroRadiance( const in vec3 viewDir, const in vec3 normal, const in float roughness ) {
			#ifdef ENVMAP_TYPE_CUBE_UV
				vec3 retroVec = normalize( mix( viewDir, normal, pow4( roughness ) ) );
				retroVec = transformDirectionByInverseViewMatrix( retroVec, viewMatrix );
				vec4 envMapColor = textureCubeUV( envMap, envMapRotation * retroVec, roughness );
				return envMapColor.rgb * envMapIntensity;
			#else
				return vec3( 0.0 );
			#endif
		}
	#endif
	#ifdef USE_ANISOTROPY
		vec3 getIBLAnisotropyRadiance( const in vec3 viewDir, const in vec3 normal, const in float roughness, const in vec3 bitangent, const in float anisotropy ) {
			#ifdef ENVMAP_TYPE_CUBE_UV
				vec3 bentNormal = cross( bitangent, viewDir );
				bentNormal = normalize( cross( bentNormal, bitangent ) );
				bentNormal = normalize( mix( bentNormal, normal, pow2( pow2( 1.0 - anisotropy * ( 1.0 - roughness ) ) ) ) );
				return getIBLRadiance( viewDir, bentNormal, roughness );
			#else
				return vec3( 0.0 );
			#endif
		}
		#ifdef USE_RETROREFLECTION
			vec3 getIBLAnisotropyRetroRadiance( const in vec3 viewDir, const in vec3 normal, const in float roughness, const in vec3 bitangent, const in float anisotropy ) {
				#ifdef ENVMAP_TYPE_CUBE_UV
					vec3 bentNormal = cross( bitangent, viewDir );
					bentNormal = normalize( cross( bentNormal, bitangent ) );
					bentNormal = normalize( mix( bentNormal, normal, pow2( pow2( 1.0 - anisotropy * ( 1.0 - roughness ) ) ) ) );
					return getIBLRetroRadiance( viewDir, bentNormal, roughness );
				#else
					return vec3( 0.0 );
				#endif
			}
		#endif
	#endif
#endif`,lg=`ToonMaterial material;
material.diffuseColor = diffuseColor.rgb;`,cg=`varying vec3 vViewPosition;
struct ToonMaterial {
	vec3 diffuseColor;
};
void RE_Direct_Toon( const in IncidentLight directLight, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in ToonMaterial material, inout ReflectedLight reflectedLight ) {
	vec3 irradiance = getGradientIrradiance( geometryNormal, directLight.direction ) * directLight.color;
	reflectedLight.directDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );
}
void RE_IndirectDiffuse_Toon( const in vec3 irradiance, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in ToonMaterial material, inout ReflectedLight reflectedLight ) {
	reflectedLight.indirectDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );
}
#define RE_Direct				RE_Direct_Toon
#define RE_IndirectDiffuse		RE_IndirectDiffuse_Toon`,hg=`BlinnPhongMaterial material;
material.diffuseColor = diffuseColor.rgb;
material.specularColor = specular;
material.specularShininess = shininess;
material.specularStrength = specularStrength;`,ug=`varying vec3 vViewPosition;
struct BlinnPhongMaterial {
	vec3 diffuseColor;
	vec3 specularColor;
	float specularShininess;
	float specularStrength;
};
void RE_Direct_BlinnPhong( const in IncidentLight directLight, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in BlinnPhongMaterial material, inout ReflectedLight reflectedLight ) {
	float dotNL = saturate( dot( geometryNormal, directLight.direction ) );
	vec3 irradiance = dotNL * directLight.color;
	reflectedLight.directDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );
	reflectedLight.directSpecular += irradiance * BRDF_BlinnPhong( directLight.direction, geometryViewDir, geometryNormal, material.specularColor, material.specularShininess ) * material.specularStrength;
}
void RE_IndirectDiffuse_BlinnPhong( const in vec3 irradiance, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in BlinnPhongMaterial material, inout ReflectedLight reflectedLight ) {
	reflectedLight.indirectDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );
}
#define RE_Direct				RE_Direct_BlinnPhong
#define RE_IndirectDiffuse		RE_IndirectDiffuse_BlinnPhong`,dg=`PhysicalMaterial material;
material.diffuseColor = diffuseColor.rgb;
material.diffuseContribution = diffuseColor.rgb * ( 1.0 - metalnessFactor );
material.metalness = metalnessFactor;
vec3 dxy = max( abs( dFdx( nonPerturbedNormal ) ), abs( dFdy( nonPerturbedNormal ) ) );
float geometryRoughness = max( max( dxy.x, dxy.y ), dxy.z );
material.roughness = max( roughnessFactor, 0.0525 );material.roughness += geometryRoughness;
material.roughness = min( material.roughness, 1.0 );
#ifdef IOR
	material.ior = ior;
	#ifdef USE_SPECULAR
		float specularIntensityFactor = specularIntensity;
		vec3 specularColorFactor = specularColor;
		#ifdef USE_SPECULAR_COLORMAP
			specularColorFactor *= texture2D( specularColorMap, vSpecularColorMapUv ).rgb;
		#endif
		#ifdef USE_SPECULAR_INTENSITYMAP
			specularIntensityFactor *= texture2D( specularIntensityMap, vSpecularIntensityMapUv ).a;
		#endif
		material.specularF90 = mix( specularIntensityFactor, 1.0, metalnessFactor );
	#else
		float specularIntensityFactor = 1.0;
		vec3 specularColorFactor = vec3( 1.0 );
		material.specularF90 = 1.0;
	#endif
	material.specularColor = min( pow2( ( material.ior - 1.0 ) / ( material.ior + 1.0 ) ) * specularColorFactor, vec3( 1.0 ) ) * specularIntensityFactor;
	material.specularColorBlended = mix( material.specularColor, diffuseColor.rgb, metalnessFactor );
#else
	material.specularColor = vec3( 0.04 );
	material.specularColorBlended = mix( material.specularColor, diffuseColor.rgb, metalnessFactor );
	material.specularF90 = 1.0;
#endif
#ifdef USE_CLEARCOAT
	material.clearcoat = clearcoat;
	material.clearcoatRoughness = clearcoatRoughness;
	material.clearcoatF0 = vec3( 0.04 );
	material.clearcoatF90 = 1.0;
	#ifdef USE_CLEARCOATMAP
		material.clearcoat *= texture2D( clearcoatMap, vClearcoatMapUv ).x;
	#endif
	#ifdef USE_CLEARCOAT_ROUGHNESSMAP
		material.clearcoatRoughness *= texture2D( clearcoatRoughnessMap, vClearcoatRoughnessMapUv ).y;
	#endif
	material.clearcoat = saturate( material.clearcoat );	material.clearcoatRoughness = max( material.clearcoatRoughness, 0.0525 );
	material.clearcoatRoughness += geometryRoughness;
	material.clearcoatRoughness = min( material.clearcoatRoughness, 1.0 );
#endif
#ifdef USE_DISPERSION
	material.dispersion = dispersion;
#endif
#ifdef USE_RETROREFLECTION
	material.retroreflectivity = retroreflectivity;
#endif
#ifdef USE_IRIDESCENCE
	material.iridescence = iridescence;
	material.iridescenceIOR = iridescenceIOR;
	#ifdef USE_IRIDESCENCEMAP
		material.iridescence *= texture2D( iridescenceMap, vIridescenceMapUv ).r;
	#endif
	#ifdef USE_IRIDESCENCE_THICKNESSMAP
		material.iridescenceThickness = (iridescenceThicknessMaximum - iridescenceThicknessMinimum) * texture2D( iridescenceThicknessMap, vIridescenceThicknessMapUv ).g + iridescenceThicknessMinimum;
	#else
		material.iridescenceThickness = iridescenceThicknessMaximum;
	#endif
#endif
#ifdef USE_SHEEN
	material.sheenColor = sheenColor;
	#ifdef USE_SHEEN_COLORMAP
		material.sheenColor *= texture2D( sheenColorMap, vSheenColorMapUv ).rgb;
	#endif
	material.sheenRoughness = clamp( sheenRoughness, 0.0001, 1.0 );
	#ifdef USE_SHEEN_ROUGHNESSMAP
		material.sheenRoughness *= texture2D( sheenRoughnessMap, vSheenRoughnessMapUv ).a;
	#endif
#endif
#ifdef USE_ANISOTROPY
	#ifdef USE_ANISOTROPYMAP
		mat2 anisotropyMat = mat2( anisotropyVector.x, anisotropyVector.y, - anisotropyVector.y, anisotropyVector.x );
		vec3 anisotropyPolar = texture2D( anisotropyMap, vAnisotropyMapUv ).rgb;
		vec2 anisotropyV = anisotropyMat * normalize( 2.0 * anisotropyPolar.rg - vec2( 1.0 ) ) * anisotropyPolar.b;
	#else
		vec2 anisotropyV = anisotropyVector;
	#endif
	material.anisotropy = length( anisotropyV );
	if( material.anisotropy == 0.0 ) {
		anisotropyV = vec2( 1.0, 0.0 );
	} else {
		anisotropyV /= material.anisotropy;
		material.anisotropy = saturate( material.anisotropy );
	}
	material.alphaT = mix( pow2( material.roughness ), 1.0, pow2( material.anisotropy ) );
	material.anisotropyT = tbn[ 0 ] * anisotropyV.x + tbn[ 1 ] * anisotropyV.y;
	material.anisotropyB = tbn[ 1 ] * anisotropyV.x - tbn[ 0 ] * anisotropyV.y;
#endif`,fg=`uniform sampler2D dfgLUT;
struct PhysicalMaterial {
	vec3 diffuseColor;
	vec3 diffuseContribution;
	vec3 specularColor;
	vec3 specularColorBlended;
	float roughness;
	float metalness;
	float specularF90;
	float dispersion;
	vec2 dfg;
	vec3 multiScatteringCompensation;
	#ifdef USE_RETROREFLECTION
		float retroreflectivity;
	#endif
	#ifdef USE_CLEARCOAT
		float clearcoat;
		float clearcoatRoughness;
		vec3 clearcoatF0;
		float clearcoatF90;
	#endif
	#ifdef USE_IRIDESCENCE
		float iridescence;
		float iridescenceIOR;
		float iridescenceThickness;
		vec3 iridescenceFresnel;
		vec3 iridescenceF0Dielectric;
		vec3 iridescenceF0Metallic;
	#endif
	#ifdef USE_SHEEN
		vec3 sheenColor;
		float sheenRoughness;
	#endif
	#ifdef IOR
		float ior;
	#endif
	#ifdef USE_TRANSMISSION
		float transmission;
		float transmissionAlpha;
		float thickness;
		float attenuationDistance;
		vec3 attenuationColor;
	#endif
	#ifdef USE_ANISOTROPY
		float anisotropy;
		float alphaT;
		vec3 anisotropyT;
		vec3 anisotropyB;
	#endif
};
vec3 clearcoatSpecularDirect = vec3( 0.0 );
vec3 clearcoatSpecularIndirect = vec3( 0.0 );
vec3 sheenSpecularDirect = vec3( 0.0 );
vec3 sheenSpecularIndirect = vec3(0.0 );
vec3 Schlick_to_F0( const in vec3 f, const in float f90, const in float dotVH ) {
    float x = clamp( 1.0 - dotVH, 0.0, 1.0 );
    float x2 = x * x;
    float x5 = clamp( x * x2 * x2, 0.0, 0.9999 );
    return ( f - vec3( f90 ) * x5 ) / ( 1.0 - x5 );
}
float V_GGX_SmithCorrelated( const in float alpha, const in float dotNL, const in float dotNV ) {
	float a2 = pow2( alpha );
	float gv = dotNL * sqrt( a2 + ( 1.0 - a2 ) * pow2( dotNV ) );
	float gl = dotNV * sqrt( a2 + ( 1.0 - a2 ) * pow2( dotNL ) );
	return 0.5 / max( gv + gl, EPSILON );
}
float D_GGX( const in float alpha, const in float dotNH ) {
	float a2 = pow2( alpha );
	float denom = pow2( dotNH ) * ( a2 - 1.0 ) + 1.0;
	return RECIPROCAL_PI * a2 / pow2( denom );
}
#ifdef USE_ANISOTROPY
	float V_GGX_SmithCorrelated_Anisotropic( const in float alphaT, const in float alphaB, const in float dotTV, const in float dotBV, const in float dotTL, const in float dotBL, const in float dotNV, const in float dotNL ) {
		float gv = dotNL * length( vec3( alphaT * dotTV, alphaB * dotBV, dotNV ) );
		float gl = dotNV * length( vec3( alphaT * dotTL, alphaB * dotBL, dotNL ) );
		return 0.5 / max( gv + gl, EPSILON );
	}
	float D_GGX_Anisotropic( const in float alphaT, const in float alphaB, const in float dotNH, const in float dotTH, const in float dotBH ) {
		float a2 = alphaT * alphaB;
		highp vec3 v = vec3( alphaB * dotTH, alphaT * dotBH, a2 * dotNH );
		highp float v2 = dot( v, v );
		float w2 = a2 / v2;
		return RECIPROCAL_PI * a2 * pow2 ( w2 );
	}
#endif
#ifdef USE_CLEARCOAT
	vec3 BRDF_GGX_Clearcoat( const in vec3 lightDir, const in vec3 viewDir, const in vec3 normal, const in PhysicalMaterial material) {
		vec3 f0 = material.clearcoatF0;
		float f90 = material.clearcoatF90;
		float roughness = material.clearcoatRoughness;
		float alpha = pow2( roughness );
		vec3 halfDir = normalize( lightDir + viewDir );
		float dotNL = saturate( dot( normal, lightDir ) );
		float dotNV = saturate( dot( normal, viewDir ) );
		float dotNH = saturate( dot( normal, halfDir ) );
		float dotVH = saturate( dot( viewDir, halfDir ) );
		vec3 F = F_Schlick( f0, f90, dotVH );
		float V = V_GGX_SmithCorrelated( alpha, dotNL, dotNV );
		float D = D_GGX( alpha, dotNH );
		return F * ( V * D );
	}
#endif
vec3 BRDF_GGX( const in vec3 lightDir, const in vec3 viewDir, const in vec3 normal, const in PhysicalMaterial material ) {
	vec3 f0 = material.specularColorBlended;
	float f90 = material.specularF90;
	float roughness = material.roughness;
	float alpha = pow2( roughness );
	vec3 halfDir = normalize( lightDir + viewDir );
	float dotNL = saturate( dot( normal, lightDir ) );
	float dotNV = saturate( dot( normal, viewDir ) );
	float dotNH = saturate( dot( normal, halfDir ) );
	float dotVH = saturate( dot( viewDir, halfDir ) );
	vec3 F = F_Schlick( f0, f90, dotVH );
	#ifdef USE_IRIDESCENCE
		F = mix( F, material.iridescenceFresnel, material.iridescence );
	#endif
	#ifdef USE_ANISOTROPY
		float dotTL = dot( material.anisotropyT, lightDir );
		float dotTV = dot( material.anisotropyT, viewDir );
		float dotTH = dot( material.anisotropyT, halfDir );
		float dotBL = dot( material.anisotropyB, lightDir );
		float dotBV = dot( material.anisotropyB, viewDir );
		float dotBH = dot( material.anisotropyB, halfDir );
		float V = V_GGX_SmithCorrelated_Anisotropic( material.alphaT, alpha, dotTV, dotBV, dotTL, dotBL, dotNV, dotNL );
		float D = D_GGX_Anisotropic( material.alphaT, alpha, dotNH, dotTH, dotBH );
	#else
		float V = V_GGX_SmithCorrelated( alpha, dotNL, dotNV );
		float D = D_GGX( alpha, dotNH );
	#endif
	return F * ( V * D );
}
vec2 LTC_Uv( const in vec3 N, const in vec3 V, const in float roughness ) {
	const float LUT_SIZE = 64.0;
	const float LUT_SCALE = ( LUT_SIZE - 1.0 ) / LUT_SIZE;
	const float LUT_BIAS = 0.5 / LUT_SIZE;
	float dotNV = saturate( dot( N, V ) );
	vec2 uv = vec2( roughness, sqrt( 1.0 - dotNV ) );
	uv = uv * LUT_SCALE + LUT_BIAS;
	return uv;
}
float LTC_ClippedSphereFormFactor( const in vec3 f ) {
	float l = length( f );
	return max( ( l * l + f.z ) / ( l + 1.0 ), 0.0 );
}
vec3 LTC_EdgeVectorFormFactor( const in vec3 v1, const in vec3 v2 ) {
	float x = dot( v1, v2 );
	float y = abs( x );
	float a = 0.8543985 + ( 0.4965155 + 0.0145206 * y ) * y;
	float b = 3.4175940 + ( 4.1616724 + y ) * y;
	float v = a / b;
	float theta_sintheta = ( x > 0.0 ) ? v : 0.5 * inversesqrt( max( 1.0 - x * x, 1e-7 ) ) - v;
	return cross( v1, v2 ) * theta_sintheta;
}
vec3 LTC_Evaluate( const in vec3 N, const in vec3 V, const in vec3 P, const in mat3 mInv, const in vec3 rectCoords[ 4 ] ) {
	vec3 v1 = rectCoords[ 1 ] - rectCoords[ 0 ];
	vec3 v2 = rectCoords[ 3 ] - rectCoords[ 0 ];
	vec3 lightNormal = cross( v1, v2 );
	if( dot( lightNormal, P - rectCoords[ 0 ] ) < 0.0 ) return vec3( 0.0 );
	vec3 T1, T2;
	T1 = normalize( V - N * dot( V, N ) );
	T2 = - cross( N, T1 );
	mat3 mat = mInv * transpose( mat3( T1, T2, N ) );
	vec3 coords[ 4 ];
	coords[ 0 ] = mat * ( rectCoords[ 0 ] - P );
	coords[ 1 ] = mat * ( rectCoords[ 1 ] - P );
	coords[ 2 ] = mat * ( rectCoords[ 2 ] - P );
	coords[ 3 ] = mat * ( rectCoords[ 3 ] - P );
	coords[ 0 ] = normalize( coords[ 0 ] );
	coords[ 1 ] = normalize( coords[ 1 ] );
	coords[ 2 ] = normalize( coords[ 2 ] );
	coords[ 3 ] = normalize( coords[ 3 ] );
	vec3 vectorFormFactor = vec3( 0.0 );
	vectorFormFactor += LTC_EdgeVectorFormFactor( coords[ 0 ], coords[ 1 ] );
	vectorFormFactor += LTC_EdgeVectorFormFactor( coords[ 1 ], coords[ 2 ] );
	vectorFormFactor += LTC_EdgeVectorFormFactor( coords[ 2 ], coords[ 3 ] );
	vectorFormFactor += LTC_EdgeVectorFormFactor( coords[ 3 ], coords[ 0 ] );
	float result = LTC_ClippedSphereFormFactor( vectorFormFactor );
	return vec3( result );
}
#if defined( USE_SHEEN )
float D_Charlie( float roughness, float dotNH ) {
	float alpha = pow2( roughness );
	float invAlpha = 1.0 / alpha;
	float cos2h = dotNH * dotNH;
	float sin2h = max( 1.0 - cos2h, 0.0078125 );
	return ( 2.0 + invAlpha ) * pow( sin2h, invAlpha * 0.5 ) / ( 2.0 * PI );
}
float V_Neubelt( float dotNV, float dotNL ) {
	return saturate( 1.0 / ( 4.0 * ( dotNL + dotNV - dotNL * dotNV ) ) );
}
vec3 BRDF_Sheen( const in vec3 lightDir, const in vec3 viewDir, const in vec3 normal, vec3 sheenColor, const in float sheenRoughness ) {
	vec3 halfDir = normalize( lightDir + viewDir );
	float dotNL = saturate( dot( normal, lightDir ) );
	float dotNV = saturate( dot( normal, viewDir ) );
	float dotNH = saturate( dot( normal, halfDir ) );
	float D = D_Charlie( sheenRoughness, dotNH );
	float V = V_Neubelt( dotNV, dotNL );
	return sheenColor * ( D * V );
}
#endif
float IBLSheenBRDF( const in vec3 normal, const in vec3 viewDir, const in float roughness ) {
	float dotNV = saturate( dot( normal, viewDir ) );
	float r2 = roughness * roughness;
	float rInv = 1.0 / ( roughness + 0.1 );
	float a = -1.9362 + 1.0678 * roughness + 0.4573 * r2 - 0.8469 * rInv;
	float b = -0.6014 + 0.5538 * roughness - 0.4670 * r2 - 0.1255 * rInv;
	float DG = exp( a * dotNV + b );
	return saturate( DG );
}
vec3 EnvironmentBRDF( const in vec3 normal, const in vec3 viewDir, const in vec3 specularColor, const in float specularF90, const in float roughness ) {
	float dotNV = saturate( dot( normal, viewDir ) );
	vec2 fab = texture2D( dfgLUT, vec2( roughness, dotNV ) ).rg;
	return specularColor * fab.x + specularF90 * fab.y;
}
#ifdef USE_IRIDESCENCE
void computeMultiscatteringIridescence( const in vec2 fab, const in vec3 specularColor, const in float specularF90, const in float iridescence, const in vec3 iridescenceF0, inout vec3 singleScatter, inout vec3 multiScatter ) {
#else
void computeMultiscattering( const in vec2 fab, const in vec3 specularColor, const in float specularF90, inout vec3 singleScatter, inout vec3 multiScatter ) {
#endif
	#ifdef USE_IRIDESCENCE
		vec3 Fr = mix( specularColor, iridescenceF0, iridescence );
	#else
		vec3 Fr = specularColor;
	#endif
	vec3 FssEss = Fr * fab.x + specularF90 * fab.y;
	float Ess = fab.x + fab.y;
	float Ems = 1.0 - Ess;
	vec3 Favg = Fr + ( 1.0 - Fr ) * 0.047619;	vec3 Fms = FssEss * Favg / ( 1.0 - Ems * Favg );
	singleScatter += FssEss;
	multiScatter += Fms * Ems;
}
#if NUM_RECT_AREA_LIGHTS > 0
	void RE_Direct_RectArea_Physical( const in RectAreaLight rectAreaLight, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in PhysicalMaterial material, inout ReflectedLight reflectedLight ) {
		vec3 normal = geometryNormal;
		vec3 viewDir = geometryViewDir;
		vec3 position = geometryPosition;
		vec3 lightPos = rectAreaLight.position;
		vec3 halfWidth = rectAreaLight.halfWidth;
		vec3 halfHeight = rectAreaLight.halfHeight;
		vec3 lightColor = rectAreaLight.color;
		float roughness = material.roughness;
		vec3 rectCoords[ 4 ];
		rectCoords[ 0 ] = lightPos + halfWidth - halfHeight;		rectCoords[ 1 ] = lightPos - halfWidth - halfHeight;
		rectCoords[ 2 ] = lightPos - halfWidth + halfHeight;
		rectCoords[ 3 ] = lightPos + halfWidth + halfHeight;
		vec2 uv = LTC_Uv( normal, viewDir, roughness );
		vec4 t1 = texture2D( ltc_1, uv );
		vec4 t2 = texture2D( ltc_2, uv );
		mat3 mInv = mat3(
			vec3( t1.x, 0, t1.y ),
			vec3(    0, 1,    0 ),
			vec3( t1.z, 0, t1.w )
		);
		vec3 fresnel = ( material.specularColorBlended * t2.x + ( material.specularF90 - material.specularColorBlended ) * t2.y );
		reflectedLight.directSpecular += lightColor * fresnel * LTC_Evaluate( normal, viewDir, position, mInv, rectCoords );
		reflectedLight.directDiffuse += lightColor * material.diffuseContribution * LTC_Evaluate( normal, viewDir, position, mat3( 1.0 ), rectCoords );
		#ifdef USE_CLEARCOAT
			vec3 Ncc = geometryClearcoatNormal;
			vec2 uvClearcoat = LTC_Uv( Ncc, viewDir, material.clearcoatRoughness );
			vec4 t1Clearcoat = texture2D( ltc_1, uvClearcoat );
			vec4 t2Clearcoat = texture2D( ltc_2, uvClearcoat );
			mat3 mInvClearcoat = mat3(
				vec3( t1Clearcoat.x, 0, t1Clearcoat.y ),
				vec3(             0, 1,             0 ),
				vec3( t1Clearcoat.z, 0, t1Clearcoat.w )
			);
			vec3 fresnelClearcoat = material.clearcoatF0 * t2Clearcoat.x + ( material.clearcoatF90 - material.clearcoatF0 ) * t2Clearcoat.y;
			clearcoatSpecularDirect += lightColor * fresnelClearcoat * LTC_Evaluate( Ncc, viewDir, position, mInvClearcoat, rectCoords );
		#endif
	}
#endif
void RE_Direct_Physical( const in IncidentLight directLight, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in PhysicalMaterial material, inout ReflectedLight reflectedLight ) {
	float dotNL = saturate( dot( geometryNormal, directLight.direction ) );
	vec3 irradiance = dotNL * directLight.color;
	#ifdef USE_CLEARCOAT
		float dotNLcc = saturate( dot( geometryClearcoatNormal, directLight.direction ) );
		vec3 ccIrradiance = dotNLcc * directLight.color;
		clearcoatSpecularDirect += ccIrradiance * BRDF_GGX_Clearcoat( directLight.direction, geometryViewDir, geometryClearcoatNormal, material );
	#endif
	#ifdef USE_SHEEN
 
 		sheenSpecularDirect += irradiance * BRDF_Sheen( directLight.direction, geometryViewDir, geometryNormal, material.sheenColor, material.sheenRoughness );
 
 		float sheenAlbedoV = IBLSheenBRDF( geometryNormal, geometryViewDir, material.sheenRoughness );
 		float sheenAlbedoL = IBLSheenBRDF( geometryNormal, directLight.direction, material.sheenRoughness );
 
 		float sheenEnergyComp = 1.0 - max3( material.sheenColor ) * max( sheenAlbedoV, sheenAlbedoL );
 
 		irradiance *= sheenEnergyComp;
 
 	#endif
	vec3 specularBRDF = BRDF_GGX( directLight.direction, geometryViewDir, geometryNormal, material );
	#ifdef USE_RETROREFLECTION
		vec3 retroViewDir = reflect( - geometryViewDir, geometryNormal );
		vec3 retroSpecularBRDF = BRDF_GGX( directLight.direction, retroViewDir, geometryNormal, material );
		specularBRDF = mix( specularBRDF, retroSpecularBRDF, saturate( material.retroreflectivity ) );
	#endif
	reflectedLight.directSpecular += irradiance * specularBRDF * material.multiScatteringCompensation;
	vec3 halfDir = normalize( directLight.direction + geometryViewDir );
	float dotVH = saturate( dot( geometryViewDir, halfDir ) );
	vec3 F = F_Schlick( material.specularColor, material.specularF90, dotVH );
	#ifdef USE_RETROREFLECTION
		vec3 retroHalfDir = normalize( directLight.direction + retroViewDir );
		float dotRetroVH = saturate( dot( retroViewDir, retroHalfDir ) );
		vec3 retroF = F_Schlick( material.specularColor, material.specularF90, dotRetroVH );
		F = mix( F, retroF, saturate( material.retroreflectivity ) );
	#endif
	reflectedLight.directDiffuse += irradiance * BRDF_Lambert( material.diffuseContribution ) * ( 1.0 - F );
}
void RE_IndirectDiffuse_Physical( const in vec3 irradiance, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in PhysicalMaterial material, inout ReflectedLight reflectedLight ) {
	vec3 singleScattering = vec3( 0.0 );
	vec3 multiScattering = vec3( 0.0 );
	#ifdef USE_IRIDESCENCE
		computeMultiscatteringIridescence( material.dfg, material.specularColor, material.specularF90, material.iridescence, material.iridescenceF0Dielectric, singleScattering, multiScattering );
	#else
		computeMultiscattering( material.dfg, material.specularColor, material.specularF90, singleScattering, multiScattering );
	#endif
	vec3 diffuse = irradiance * BRDF_Lambert( material.diffuseContribution ) * ( 1.0 - singleScattering - multiScattering );
	#ifdef USE_SHEEN
		float sheenAlbedo = IBLSheenBRDF( geometryNormal, geometryViewDir, material.sheenRoughness );
		sheenSpecularIndirect += irradiance * material.sheenColor * sheenAlbedo * RECIPROCAL_PI;
		float sheenEnergyComp = 1.0 - max3( material.sheenColor ) * sheenAlbedo;
		diffuse *= sheenEnergyComp;
	#endif
	reflectedLight.indirectDiffuse += diffuse;
}
void RE_IndirectSpecular_Physical( const in vec3 radiance, const in vec3 irradiance, const in vec3 clearcoatRadiance, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in PhysicalMaterial material, inout ReflectedLight reflectedLight) {
	#ifdef USE_CLEARCOAT
		clearcoatSpecularIndirect += clearcoatRadiance * EnvironmentBRDF( geometryClearcoatNormal, geometryViewDir, material.clearcoatF0, material.clearcoatF90, material.clearcoatRoughness );
	#endif
	#ifdef USE_SHEEN
		sheenSpecularIndirect += irradiance * material.sheenColor * IBLSheenBRDF( geometryNormal, geometryViewDir, material.sheenRoughness ) * RECIPROCAL_PI;
 	#endif
	vec3 singleScatteringDielectric = vec3( 0.0 );
	vec3 multiScatteringDielectric = vec3( 0.0 );
	vec3 singleScatteringMetallic = vec3( 0.0 );
	vec3 multiScatteringMetallic = vec3( 0.0 );
	#ifdef USE_IRIDESCENCE
		computeMultiscatteringIridescence( material.dfg, material.specularColor, material.specularF90, material.iridescence, material.iridescenceF0Dielectric, singleScatteringDielectric, multiScatteringDielectric );
		computeMultiscatteringIridescence( material.dfg, material.diffuseColor, material.specularF90, material.iridescence, material.iridescenceF0Metallic, singleScatteringMetallic, multiScatteringMetallic );
	#else
		computeMultiscattering( material.dfg, material.specularColor, material.specularF90, singleScatteringDielectric, multiScatteringDielectric );
		computeMultiscattering( material.dfg, material.diffuseColor, material.specularF90, singleScatteringMetallic, multiScatteringMetallic );
	#endif
	vec3 singleScattering = mix( singleScatteringDielectric, singleScatteringMetallic, material.metalness );
	vec3 multiScattering = mix( multiScatteringDielectric, multiScatteringMetallic, material.metalness );
	vec3 totalScatteringDielectric = singleScatteringDielectric + multiScatteringDielectric;
	vec3 diffuse = material.diffuseContribution * ( 1.0 - totalScatteringDielectric );
	vec3 cosineWeightedIrradiance = irradiance * RECIPROCAL_PI;
	vec3 indirectSpecular = radiance * singleScattering;
	indirectSpecular += multiScattering * cosineWeightedIrradiance;
	vec3 indirectDiffuse = diffuse * cosineWeightedIrradiance;
	#ifdef USE_SHEEN
		float sheenAlbedo = IBLSheenBRDF( geometryNormal, geometryViewDir, material.sheenRoughness );
		float sheenEnergyComp = 1.0 - max3( material.sheenColor ) * sheenAlbedo;
		indirectSpecular *= sheenEnergyComp;
		indirectDiffuse *= sheenEnergyComp;
	#endif
	reflectedLight.indirectSpecular += indirectSpecular;
	reflectedLight.indirectDiffuse += indirectDiffuse;
}
#define RE_Direct				RE_Direct_Physical
#define RE_Direct_RectArea		RE_Direct_RectArea_Physical
#define RE_IndirectDiffuse		RE_IndirectDiffuse_Physical
#define RE_IndirectSpecular		RE_IndirectSpecular_Physical
float computeSpecularOcclusion( const in float dotNV, const in float ambientOcclusion, const in float roughness ) {
	return saturate( pow( dotNV + ambientOcclusion, exp2( - 16.0 * roughness - 1.0 ) ) - 1.0 + ambientOcclusion );
}`,pg=`
vec3 geometryPosition = - vViewPosition;
vec3 geometryNormal = normal;
vec3 geometryViewDir = ( isOrthographic ) ? vec3( 0, 0, 1 ) : normalize( vViewPosition );
vec3 geometryClearcoatNormal = vec3( 0.0 );
#ifdef USE_CLEARCOAT
	geometryClearcoatNormal = clearcoatNormal;
#endif
#ifdef USE_IRIDESCENCE
	float dotNVi = saturate( dot( normal, geometryViewDir ) );
	if ( material.iridescenceThickness == 0.0 ) {
		material.iridescence = 0.0;
	} else {
		material.iridescence = saturate( material.iridescence );
	}
	if ( material.iridescence > 0.0 ) {
		vec3 iridescenceFresnelDielectric = evalIridescence( 1.0, material.iridescenceIOR, dotNVi, material.iridescenceThickness, material.specularColor );
		vec3 iridescenceFresnelMetallic = evalIridescence( 1.0, material.iridescenceIOR, dotNVi, material.iridescenceThickness, material.diffuseColor );
		material.iridescenceFresnel = mix( iridescenceFresnelDielectric, iridescenceFresnelMetallic, material.metalness );
		material.iridescenceF0Dielectric = Schlick_to_F0( iridescenceFresnelDielectric, 1.0, dotNVi );
		material.iridescenceF0Metallic = Schlick_to_F0( iridescenceFresnelMetallic, 1.0, dotNVi );
	}
#endif
#ifdef STANDARD
	float dotNVms = saturate( dot( geometryNormal, geometryViewDir ) );
	material.dfg = texture2D( dfgLUT, vec2( material.roughness, dotNVms ) ).rg;
	#if ( NUM_SUN_LIGHTS > 0 || NUM_DIR_LIGHTS > 0 || NUM_POINT_LIGHTS > 0 || NUM_SPOT_LIGHTS > 0 )
		float EssMs = material.dfg.x + material.dfg.y;
		material.multiScatteringCompensation = 1.0 + material.specularColorBlended * ( 1.0 / EssMs - 1.0 );
	#endif
#endif
IncidentLight directLight;
#if ( NUM_POINT_LIGHTS > 0 ) && defined( RE_Direct )
	PointLight pointLight;
	#if defined( USE_SHADOWMAP ) && NUM_POINT_LIGHT_SHADOWS > 0
	PointLightShadow pointLightShadow;
	#endif
	#pragma unroll_loop_start
	for ( int i = 0; i < NUM_POINT_LIGHTS; i ++ ) {
		pointLight = pointLights[ i ];
		getPointLightInfo( pointLight, geometryPosition, directLight );
		#if defined( USE_SHADOWMAP ) && ( UNROLLED_LOOP_INDEX < NUM_POINT_LIGHT_SHADOWS ) && ( defined( SHADOWMAP_TYPE_PCF ) || defined( SHADOWMAP_TYPE_BASIC ) )
		pointLightShadow = pointLightShadows[ i ];
		directLight.color *= ( directLight.visible && receiveShadow ) ? getPointShadow( pointShadowMap[ i ], pointLightShadow.shadowMapSize, pointLightShadow.shadowIntensity, pointLightShadow.shadowBias, pointLightShadow.shadowRadius, vPointShadowCoord[ i ], pointLightShadow.shadowCameraNear, pointLightShadow.shadowCameraFar ) : 1.0;
		#endif
		RE_Direct( directLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );
	}
	#pragma unroll_loop_end
#endif
#if ( NUM_SPOT_LIGHTS > 0 ) && defined( RE_Direct )
	SpotLight spotLight;
	vec4 spotColor;
	vec3 spotLightCoord;
	bool inSpotLightMap;
	#if defined( USE_SHADOWMAP ) && NUM_SPOT_LIGHT_SHADOWS > 0
	SpotLightShadow spotLightShadow;
	#endif
	#pragma unroll_loop_start
	for ( int i = 0; i < NUM_SPOT_LIGHTS; i ++ ) {
		spotLight = spotLights[ i ];
		getSpotLightInfo( spotLight, geometryPosition, directLight );
		#if ( UNROLLED_LOOP_INDEX < NUM_SPOT_LIGHT_SHADOWS_WITH_MAPS )
		#define SPOT_LIGHT_MAP_INDEX UNROLLED_LOOP_INDEX
		#elif ( UNROLLED_LOOP_INDEX < NUM_SPOT_LIGHT_SHADOWS )
		#define SPOT_LIGHT_MAP_INDEX NUM_SPOT_LIGHT_MAPS
		#else
		#define SPOT_LIGHT_MAP_INDEX ( UNROLLED_LOOP_INDEX - NUM_SPOT_LIGHT_SHADOWS + NUM_SPOT_LIGHT_SHADOWS_WITH_MAPS )
		#endif
		#if ( SPOT_LIGHT_MAP_INDEX < NUM_SPOT_LIGHT_MAPS )
			spotLightCoord = vSpotLightCoord[ i ].xyz / vSpotLightCoord[ i ].w;
			inSpotLightMap = all( lessThan( abs( spotLightCoord * 2. - 1. ), vec3( 1.0 ) ) );
			spotColor = texture2D( spotLightMap[ SPOT_LIGHT_MAP_INDEX ], spotLightCoord.xy );
			directLight.color = inSpotLightMap ? directLight.color * spotColor.rgb : directLight.color;
		#endif
		#undef SPOT_LIGHT_MAP_INDEX
		#if defined( USE_SHADOWMAP ) && ( UNROLLED_LOOP_INDEX < NUM_SPOT_LIGHT_SHADOWS )
		spotLightShadow = spotLightShadows[ i ];
		directLight.color *= ( directLight.visible && receiveShadow ) ? getShadow( spotShadowMap[ i ], spotLightShadow.shadowMapSize, spotLightShadow.shadowIntensity, spotLightShadow.shadowBias, spotLightShadow.shadowRadius, vSpotLightCoord[ i ] ) : 1.0;
		#endif
		RE_Direct( directLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );
	}
	#pragma unroll_loop_end
#endif
#if ( NUM_SUN_LIGHTS > 0 ) && defined( RE_Direct )
	SunLight sunLight;
	#if defined( USE_SHADOWMAP ) && NUM_SUN_LIGHT_SHADOWS > 0
	SunLightShadow sunLightShadow;
	#endif
	#pragma unroll_loop_start
	for ( int i = 0; i < NUM_SUN_LIGHTS; i ++ ) {
		sunLight = sunLights[ i ];
		getSunLightInfo( sunLight, directLight );
		#if defined( USE_SHADOWMAP ) && ( UNROLLED_LOOP_INDEX < NUM_SUN_LIGHT_SHADOWS )
		sunLightShadow = sunLightShadows[ i ];
		directLight.color *= ( directLight.visible && receiveShadow ) ? getSunShadow( sunShadowMap[ i ], sunLightShadow, UNROLLED_LOOP_INDEX ) : 1.0;
		#endif
		RE_Direct( directLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );
	}
	#pragma unroll_loop_end
#endif
#if ( NUM_DIR_LIGHTS > 0 ) && defined( RE_Direct )
	DirectionalLight directionalLight;
	#if defined( USE_SHADOWMAP ) && NUM_DIR_LIGHT_SHADOWS > 0
	DirectionalLightShadow directionalLightShadow;
	#endif
	#pragma unroll_loop_start
	for ( int i = 0; i < NUM_DIR_LIGHTS; i ++ ) {
		directionalLight = directionalLights[ i ];
		getDirectionalLightInfo( directionalLight, directLight );
		#if defined( USE_SHADOWMAP ) && ( UNROLLED_LOOP_INDEX < NUM_DIR_LIGHT_SHADOWS )
		directionalLightShadow = directionalLightShadows[ i ];
		directLight.color *= ( directLight.visible && receiveShadow ) ? getShadow( directionalShadowMap[ i ], directionalLightShadow.shadowMapSize, directionalLightShadow.shadowIntensity, directionalLightShadow.shadowBias, directionalLightShadow.shadowRadius, vDirectionalShadowCoord[ i ] ) : 1.0;
		#endif
		RE_Direct( directLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );
	}
	#pragma unroll_loop_end
#endif
#if ( NUM_RECT_AREA_LIGHTS > 0 ) && defined( RE_Direct_RectArea )
	RectAreaLight rectAreaLight;
	#pragma unroll_loop_start
	for ( int i = 0; i < NUM_RECT_AREA_LIGHTS; i ++ ) {
		rectAreaLight = rectAreaLights[ i ];
		RE_Direct_RectArea( rectAreaLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );
	}
	#pragma unroll_loop_end
#endif
#if defined( RE_IndirectDiffuse )
	vec3 iblIrradiance = vec3( 0.0 );
	vec3 irradiance = getAmbientLightIrradiance( ambientLightColor );
	#if defined( USE_LIGHT_PROBES )
		irradiance += getLightProbeIrradiance( lightProbe, geometryNormal );
	#endif
	#if ( NUM_HEMI_LIGHTS > 0 )
		#pragma unroll_loop_start
		for ( int i = 0; i < NUM_HEMI_LIGHTS; i ++ ) {
			irradiance += getHemisphereLightIrradiance( hemisphereLights[ i ], geometryNormal );
		}
		#pragma unroll_loop_end
	#endif
	#ifdef USE_LIGHT_PROBES_GRID
		vec3 probeWorldPos = ( ( vec4( geometryPosition, 1.0 ) - viewMatrix[ 3 ] ) * viewMatrix ).xyz;
		vec3 probeWorldNormal = transformNormalByInverseViewMatrix( geometryNormal, viewMatrix );
		irradiance += getLightProbeGridIrradiance( probeWorldPos, probeWorldNormal );
	#endif
#endif
#if defined( RE_IndirectSpecular )
	vec3 radiance = vec3( 0.0 );
	vec3 clearcoatRadiance = vec3( 0.0 );
#endif`,mg=`#if defined( RE_IndirectDiffuse )
	#ifdef USE_LIGHTMAP
		vec4 lightMapTexel = texture2D( lightMap, vLightMapUv );
		vec3 lightMapIrradiance = lightMapTexel.rgb * lightMapIntensity;
		irradiance += lightMapIrradiance;
	#endif
	#if defined( USE_ENVMAP ) && defined( ENVMAP_TYPE_CUBE_UV )
		#if defined( STANDARD ) || defined( LAMBERT ) || defined( PHONG )
			iblIrradiance += getIBLIrradiance( geometryNormal );
		#endif
	#endif
#endif
#if defined( USE_ENVMAP ) && defined( RE_IndirectSpecular )
	#ifdef USE_ANISOTROPY
		vec3 iblRadiance = getIBLAnisotropyRadiance( geometryViewDir, geometryNormal, material.roughness, material.anisotropyB, material.anisotropy );
	#else
		vec3 iblRadiance = getIBLRadiance( geometryViewDir, geometryNormal, material.roughness );
	#endif
	#ifdef USE_RETROREFLECTION
		#ifdef USE_ANISOTROPY
			vec3 retroIBLRadiance = getIBLAnisotropyRetroRadiance( geometryViewDir, geometryNormal, material.roughness, material.anisotropyB, material.anisotropy );
		#else
			vec3 retroIBLRadiance = getIBLRetroRadiance( geometryViewDir, geometryNormal, material.roughness );
		#endif
		iblRadiance = mix( iblRadiance, retroIBLRadiance, saturate( material.retroreflectivity ) );
	#endif
	radiance += iblRadiance;
	#ifdef USE_CLEARCOAT
		clearcoatRadiance += getIBLRadiance( geometryViewDir, geometryClearcoatNormal, material.clearcoatRoughness );
	#endif
#endif`,gg=`#if defined( RE_IndirectDiffuse )
	#if defined( LAMBERT ) || defined( PHONG )
		irradiance += iblIrradiance;
	#endif
	RE_IndirectDiffuse( irradiance, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );
#endif
#if defined( RE_IndirectSpecular )
	RE_IndirectSpecular( radiance, iblIrradiance, clearcoatRadiance, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );
#endif`,_g=`#ifdef USE_LIGHT_PROBES_GRID
uniform highp sampler3D probesSH;
uniform vec3 probesMin;
uniform vec3 probesMax;
uniform vec3 probesResolution;
vec3 getLightProbeGridIrradiance( vec3 worldPos, vec3 worldNormal ) {
	vec3 res = probesResolution;
	vec3 gridRange = probesMax - probesMin;
	vec3 resMinusOne = res - 1.0;
	vec3 probeSpacing = gridRange / resMinusOne;
	vec3 samplePos = worldPos + worldNormal * probeSpacing * 0.5;
	vec3 uvw = clamp( ( samplePos - probesMin ) / gridRange, 0.0, 1.0 );
	uvw = uvw * resMinusOne / res + 0.5 / res;
	float nz          = res.z;
	float paddedSlices = nz + 2.0;
	float atlasDepth  = 7.0 * paddedSlices;
	float uvZBase     = uvw.z * nz + 1.0;
	vec4 s0 = texture( probesSH, vec3( uvw.xy, ( uvZBase                       ) / atlasDepth ) );
	vec4 s1 = texture( probesSH, vec3( uvw.xy, ( uvZBase +       paddedSlices   ) / atlasDepth ) );
	vec4 s2 = texture( probesSH, vec3( uvw.xy, ( uvZBase + 2.0 * paddedSlices   ) / atlasDepth ) );
	vec4 s3 = texture( probesSH, vec3( uvw.xy, ( uvZBase + 3.0 * paddedSlices   ) / atlasDepth ) );
	vec4 s4 = texture( probesSH, vec3( uvw.xy, ( uvZBase + 4.0 * paddedSlices   ) / atlasDepth ) );
	vec4 s5 = texture( probesSH, vec3( uvw.xy, ( uvZBase + 5.0 * paddedSlices   ) / atlasDepth ) );
	vec4 s6 = texture( probesSH, vec3( uvw.xy, ( uvZBase + 6.0 * paddedSlices   ) / atlasDepth ) );
	vec3 c0 = s0.xyz;
	vec3 c1 = vec3( s0.w, s1.xy );
	vec3 c2 = vec3( s1.zw, s2.x );
	vec3 c3 = s2.yzw;
	vec3 c4 = s3.xyz;
	vec3 c5 = vec3( s3.w, s4.xy );
	vec3 c6 = vec3( s4.zw, s5.x );
	vec3 c7 = s5.yzw;
	vec3 c8 = s6.xyz;
	float x = worldNormal.x, y = worldNormal.y, z = worldNormal.z;
	vec3 result = c0 * 0.886227;
	result += c1 * 2.0 * 0.511664 * y;
	result += c2 * 2.0 * 0.511664 * z;
	result += c3 * 2.0 * 0.511664 * x;
	result += c4 * 2.0 * 0.429043 * x * y;
	result += c5 * 2.0 * 0.429043 * y * z;
	result += c6 * ( 0.743125 * z * z - 0.247708 );
	result += c7 * 2.0 * 0.429043 * x * z;
	result += c8 * 0.429043 * ( x * x - y * y );
	return max( result, vec3( 0.0 ) );
}
#endif`,xg=`#if defined( USE_LOGARITHMIC_DEPTH_BUFFER )
	gl_FragDepth = vIsPerspective == 0.0 ? gl_FragCoord.z : log2( vFragDepth ) * logDepthBufFC * 0.5;
#endif`,yg=`#if defined( USE_LOGARITHMIC_DEPTH_BUFFER )
	uniform float logDepthBufFC;
	varying float vFragDepth;
	varying float vIsPerspective;
#endif`,vg=`#ifdef USE_LOGARITHMIC_DEPTH_BUFFER
	varying float vFragDepth;
	varying float vIsPerspective;
#endif`,Mg=`#ifdef USE_LOGARITHMIC_DEPTH_BUFFER
	vFragDepth = 1.0 + gl_Position.w;
	vIsPerspective = float( isPerspectiveMatrix( projectionMatrix ) );
#endif`,Sg=`#ifdef USE_MAP
	vec4 sampledDiffuseColor = texture2D( map, vMapUv );
	#ifdef DECODE_VIDEO_TEXTURE
		sampledDiffuseColor = sRGBTransferEOTF( sampledDiffuseColor );
	#endif
	diffuseColor *= sampledDiffuseColor;
#endif`,bg=`#ifdef USE_MAP
	uniform sampler2D map;
#endif`,Eg=`#if defined( USE_MAP ) || defined( USE_ALPHAMAP )
	#if defined( USE_POINTS_UV )
		vec2 uv = vUv;
	#else
		vec2 uv = ( uvTransform * vec3( gl_PointCoord.x, 1.0 - gl_PointCoord.y, 1 ) ).xy;
	#endif
#endif
#ifdef USE_MAP
	diffuseColor *= texture2D( map, uv );
#endif
#ifdef USE_ALPHAMAP
	diffuseColor.a *= texture2D( alphaMap, uv ).g;
#endif`,Tg=`#if defined( USE_POINTS_UV )
	varying vec2 vUv;
#else
	#if defined( USE_MAP ) || defined( USE_ALPHAMAP )
		uniform mat3 uvTransform;
	#endif
#endif
#ifdef USE_MAP
	uniform sampler2D map;
#endif
#ifdef USE_ALPHAMAP
	uniform sampler2D alphaMap;
#endif`,wg=`float metalnessFactor = metalness;
#ifdef USE_METALNESSMAP
	vec4 texelMetalness = texture2D( metalnessMap, vMetalnessMapUv );
	metalnessFactor *= texelMetalness.b;
#endif`,Ag=`#ifdef USE_METALNESSMAP
	uniform sampler2D metalnessMap;
#endif`,Rg=`#ifdef USE_INSTANCING_MORPH
	float morphTargetInfluences[ MORPHTARGETS_COUNT ];
	float morphTargetBaseInfluence = texelFetch( morphTexture, ivec2( 0, gl_InstanceID ), 0 ).r;
	for ( int i = 0; i < MORPHTARGETS_COUNT; i ++ ) {
		morphTargetInfluences[i] =  texelFetch( morphTexture, ivec2( i + 1, gl_InstanceID ), 0 ).r;
	}
#endif`,Cg=`#if defined( USE_MORPHCOLORS )
	vColor *= morphTargetBaseInfluence;
	for ( int i = 0; i < MORPHTARGETS_COUNT; i ++ ) {
		#if defined( USE_COLOR_ALPHA )
			if ( morphTargetInfluences[ i ] != 0.0 ) vColor += getMorph( gl_VertexID, i, 2 ) * morphTargetInfluences[ i ];
		#elif defined( USE_COLOR )
			if ( morphTargetInfluences[ i ] != 0.0 ) vColor += getMorph( gl_VertexID, i, 2 ).rgb * morphTargetInfluences[ i ];
		#endif
	}
#endif`,Pg=`#ifdef USE_MORPHNORMALS
	objectNormal *= morphTargetBaseInfluence;
	for ( int i = 0; i < MORPHTARGETS_COUNT; i ++ ) {
		if ( morphTargetInfluences[ i ] != 0.0 ) objectNormal += getMorph( gl_VertexID, i, 1 ).xyz * morphTargetInfluences[ i ];
	}
#endif`,Ig=`#ifdef USE_MORPHTARGETS
	#ifndef USE_INSTANCING_MORPH
		uniform float morphTargetBaseInfluence;
		uniform float morphTargetInfluences[ MORPHTARGETS_COUNT ];
	#endif
	uniform sampler2DArray morphTargetsTexture;
	uniform ivec2 morphTargetsTextureSize;
	vec4 getMorph( const in int vertexIndex, const in int morphTargetIndex, const in int offset ) {
		int texelIndex = vertexIndex * MORPHTARGETS_TEXTURE_STRIDE + offset;
		int y = texelIndex / morphTargetsTextureSize.x;
		int x = texelIndex - y * morphTargetsTextureSize.x;
		ivec3 morphUV = ivec3( x, y, morphTargetIndex );
		return texelFetch( morphTargetsTexture, morphUV, 0 );
	}
#endif`,Lg=`#ifdef USE_MORPHTARGETS
	transformed *= morphTargetBaseInfluence;
	for ( int i = 0; i < MORPHTARGETS_COUNT; i ++ ) {
		if ( morphTargetInfluences[ i ] != 0.0 ) transformed += getMorph( gl_VertexID, i, 0 ).xyz * morphTargetInfluences[ i ];
	}
#endif`,Dg=`float faceDirection = gl_FrontFacing ? 1.0 : - 1.0;
#ifdef FLAT_SHADED
	vec3 fdx = dFdx( vViewPosition );
	vec3 fdy = dFdy( vViewPosition );
	vec3 normal = normalize( cross( fdx, fdy ) );
#else
	vec3 normal = normalize( vNormal );
	#ifdef DOUBLE_SIDED
		normal *= faceDirection;
	#endif
#endif
#if defined( USE_NORMALMAP_TANGENTSPACE ) || defined( USE_CLEARCOAT_NORMALMAP ) || defined( USE_ANISOTROPY )
	#ifdef USE_TANGENT
		mat3 tbn = mat3( normalize( vTangent ), normalize( vBitangent ), normal );
	#else
		mat3 tbn = getTangentFrame( - vViewPosition, normal,
		#if defined( USE_NORMALMAP )
			vNormalMapUv
		#elif defined( USE_CLEARCOAT_NORMALMAP )
			vClearcoatNormalMapUv
		#else
			vUv
		#endif
		);
	#endif
	#ifdef DOUBLE_SIDED
		tbn[0] *= faceDirection;
		tbn[1] *= faceDirection;
	#endif
#endif
#ifdef USE_CLEARCOAT_NORMALMAP
	#ifdef USE_TANGENT
		mat3 tbn2 = mat3( normalize( vTangent ), normalize( vBitangent ), normal );
	#else
		mat3 tbn2 = getTangentFrame( - vViewPosition, normal, vClearcoatNormalMapUv );
	#endif
	#ifdef DOUBLE_SIDED
		tbn2[0] *= faceDirection;
		tbn2[1] *= faceDirection;
	#endif
#endif
vec3 nonPerturbedNormal = normal;`,Ug=`#ifdef USE_NORMALMAP_OBJECTSPACE
	normal = texture2D( normalMap, vNormalMapUv ).xyz * 2.0 - 1.0;
	#ifdef FLIP_SIDED
		normal = - normal;
	#endif
	#ifdef DOUBLE_SIDED
		normal = normal * faceDirection;
	#endif
	normal = normalize( normalMatrix * normal );
#elif defined( USE_NORMALMAP_TANGENTSPACE )
	vec3 mapN = texture2D( normalMap, vNormalMapUv ).xyz * 2.0 - 1.0;
	#if defined( USE_PACKED_NORMALMAP )
		mapN = vec3( mapN.xy, sqrt( saturate( 1.0 - dot( mapN.xy, mapN.xy ) ) ) );
	#endif
	mapN.xy *= normalScale;
	normal = normalize( tbn * mapN );
#elif defined( USE_BUMPMAP )
	normal = perturbNormalArb( - vViewPosition, normal, dHdxy_fwd(), faceDirection );
#endif`,Ng=`#ifndef FLAT_SHADED
	varying vec3 vNormal;
	#ifdef USE_TANGENT
		varying vec3 vTangent;
		varying vec3 vBitangent;
	#endif
#endif`,Fg=`#ifndef FLAT_SHADED
	varying vec3 vNormal;
	#ifdef USE_TANGENT
		varying vec3 vTangent;
		varying vec3 vBitangent;
	#endif
#endif`,Og=`#ifndef FLAT_SHADED
	vNormal = normalize( transformedNormal );
	#ifdef USE_TANGENT
		vTangent = normalize( transformedTangent );
		vBitangent = normalize( cross( vNormal, vTangent ) * tangent.w );
		#ifdef FLIP_SIDED
			vBitangent = - vBitangent;
		#endif
	#endif
#endif`,Bg=`#ifdef USE_NORMALMAP
	uniform sampler2D normalMap;
	uniform vec2 normalScale;
#endif
#ifdef USE_NORMALMAP_OBJECTSPACE
	uniform mat3 normalMatrix;
#endif
#if ! defined ( USE_TANGENT ) && ( defined ( USE_NORMALMAP_TANGENTSPACE ) || defined ( USE_CLEARCOAT_NORMALMAP ) || defined( USE_ANISOTROPY ) )
	mat3 getTangentFrame( vec3 eye_pos, vec3 surf_norm, vec2 uv ) {
		vec3 q0 = dFdx( eye_pos.xyz );
		vec3 q1 = dFdy( eye_pos.xyz );
		vec2 st0 = dFdx( uv.st );
		vec2 st1 = dFdy( uv.st );
		vec3 N = surf_norm;
		vec3 q1perp = cross( q1, N );
		vec3 q0perp = cross( N, q0 );
		vec3 T = q1perp * st0.x + q0perp * st1.x;
		vec3 B = q1perp * st0.y + q0perp * st1.y;
		float det = max( dot( T, T ), dot( B, B ) );
		float scale = ( det == 0.0 ) ? 0.0 : inversesqrt( det );
		return mat3( T * scale, B * scale, N );
	}
#endif`,zg=`#ifdef USE_CLEARCOAT
	vec3 clearcoatNormal = nonPerturbedNormal;
#endif`,kg=`#ifdef USE_CLEARCOAT_NORMALMAP
	vec3 clearcoatMapN = texture2D( clearcoatNormalMap, vClearcoatNormalMapUv ).xyz * 2.0 - 1.0;
	clearcoatMapN.xy *= clearcoatNormalScale;
	clearcoatNormal = normalize( tbn2 * clearcoatMapN );
#endif`,Hg=`#ifdef USE_CLEARCOATMAP
	uniform sampler2D clearcoatMap;
#endif
#ifdef USE_CLEARCOAT_NORMALMAP
	uniform sampler2D clearcoatNormalMap;
	uniform vec2 clearcoatNormalScale;
#endif
#ifdef USE_CLEARCOAT_ROUGHNESSMAP
	uniform sampler2D clearcoatRoughnessMap;
#endif`,Vg=`#ifdef USE_IRIDESCENCEMAP
	uniform sampler2D iridescenceMap;
#endif
#ifdef USE_IRIDESCENCE_THICKNESSMAP
	uniform sampler2D iridescenceThicknessMap;
#endif`,Gg=`#ifdef OPAQUE
diffuseColor.a = 1.0;
#endif
#ifdef USE_TRANSMISSION
diffuseColor.a *= material.transmissionAlpha;
#endif
gl_FragColor = vec4( outgoingLight, diffuseColor.a );`,Wg=`vec3 packNormalToRGB( const in vec3 normal ) {
	return normalize( normal ) * 0.5 + 0.5;
}
vec3 unpackRGBToNormal( const in vec3 rgb ) {
	return 2.0 * rgb.xyz - 1.0;
}
const float PackUpscale = 256. / 255.;const float UnpackDownscale = 255. / 256.;const float ShiftRight8 = 1. / 256.;
const float Inv255 = 1. / 255.;
const vec4 PackFactors = vec4( 1.0, 256.0, 256.0 * 256.0, 256.0 * 256.0 * 256.0 );
const vec2 UnpackFactors2 = vec2( UnpackDownscale, 1.0 / PackFactors.g );
const vec3 UnpackFactors3 = vec3( UnpackDownscale / PackFactors.rg, 1.0 / PackFactors.b );
const vec4 UnpackFactors4 = vec4( UnpackDownscale / PackFactors.rgb, 1.0 / PackFactors.a );
vec4 packDepthToRGBA( const in float v ) {
	if( v <= 0.0 )
		return vec4( 0., 0., 0., 0. );
	if( v >= 1.0 )
		return vec4( 1., 1., 1., 1. );
	float vuf;
	float af = modf( v * PackFactors.a, vuf );
	float bf = modf( vuf * ShiftRight8, vuf );
	float gf = modf( vuf * ShiftRight8, vuf );
	return vec4( vuf * Inv255, gf * PackUpscale, bf * PackUpscale, af );
}
vec3 packDepthToRGB( const in float v ) {
	if( v <= 0.0 )
		return vec3( 0., 0., 0. );
	if( v >= 1.0 )
		return vec3( 1., 1., 1. );
	float vuf;
	float bf = modf( v * PackFactors.b, vuf );
	float gf = modf( vuf * ShiftRight8, vuf );
	return vec3( vuf * Inv255, gf * PackUpscale, bf );
}
vec2 packDepthToRG( const in float v ) {
	if( v <= 0.0 )
		return vec2( 0., 0. );
	if( v >= 1.0 )
		return vec2( 1., 1. );
	float vuf;
	float gf = modf( v * 256., vuf );
	return vec2( vuf * Inv255, gf );
}
float unpackRGBAToDepth( const in vec4 v ) {
	return dot( v, UnpackFactors4 );
}
float unpackRGBToDepth( const in vec3 v ) {
	return dot( v, UnpackFactors3 );
}
float unpackRGToDepth( const in vec2 v ) {
	return v.r * UnpackFactors2.r + v.g * UnpackFactors2.g;
}
vec4 pack2HalfToRGBA( const in vec2 v ) {
	vec4 r = vec4( v.x, fract( v.x * 255.0 ), v.y, fract( v.y * 255.0 ) );
	return vec4( r.x - r.y / 255.0, r.y, r.z - r.w / 255.0, r.w );
}
vec2 unpackRGBATo2Half( const in vec4 v ) {
	return vec2( v.x + ( v.y / 255.0 ), v.z + ( v.w / 255.0 ) );
}
float viewZToOrthographicDepth( const in float viewZ, const in float near, const in float far ) {
	return ( viewZ + near ) / ( near - far );
}
float orthographicDepthToViewZ( const in float depth, const in float near, const in float far ) {
	#ifdef USE_REVERSED_DEPTH_BUFFER
	
		return depth * ( far - near ) - far;
	#else
		return depth * ( near - far ) - near;
	#endif
}
float viewZToPerspectiveDepth( const in float viewZ, const in float near, const in float far ) {
	return ( ( near + viewZ ) * far ) / ( ( far - near ) * viewZ );
}
float perspectiveDepthToViewZ( const in float depth, const in float near, const in float far ) {
	
	#ifdef USE_REVERSED_DEPTH_BUFFER
		return ( near * far ) / ( ( near - far ) * depth - near );
	#else
		return ( near * far ) / ( ( far - near ) * depth - far );
	#endif
}`,Xg=`#ifdef PREMULTIPLIED_ALPHA
	gl_FragColor.rgb *= gl_FragColor.a;
#endif`,qg=`vec4 mvPosition = vec4( transformed, 1.0 );
#ifdef USE_BATCHING
	mvPosition = batchingMatrix * mvPosition;
#endif
#ifdef USE_INSTANCING
	mvPosition = instanceMatrix * mvPosition;
#endif
mvPosition = modelViewMatrix * mvPosition;
gl_Position = projectionMatrix * mvPosition;`,Yg=`#ifdef DITHERING
	gl_FragColor.rgb = dithering( gl_FragColor.rgb );
#endif`,Zg=`#ifdef DITHERING
	vec3 dithering( vec3 color ) {
		float grid_position = rand( gl_FragCoord.xy );
		vec3 dither_shift_RGB = vec3( 0.25 / 255.0, -0.25 / 255.0, 0.25 / 255.0 );
		dither_shift_RGB = mix( 2.0 * dither_shift_RGB, -2.0 * dither_shift_RGB, grid_position );
		return color + dither_shift_RGB;
	}
#endif`,Jg=`float roughnessFactor = roughness;
#ifdef USE_ROUGHNESSMAP
	vec4 texelRoughness = texture2D( roughnessMap, vRoughnessMapUv );
	roughnessFactor *= texelRoughness.g;
#endif`,$g=`#ifdef USE_ROUGHNESSMAP
	uniform sampler2D roughnessMap;
#endif`,Kg=`#if NUM_SPOT_LIGHT_COORDS > 0
	varying vec4 vSpotLightCoord[ NUM_SPOT_LIGHT_COORDS ];
#endif
#if NUM_SPOT_LIGHT_MAPS > 0
	uniform sampler2D spotLightMap[ NUM_SPOT_LIGHT_MAPS ];
#endif
#ifdef USE_SHADOWMAP
	#if NUM_SUN_LIGHT_SHADOWS > 0
		#define SUN_LIGHT_CASCADES 2
		#if defined( SHADOWMAP_TYPE_PCF )
			uniform sampler2DShadow sunShadowMap[ NUM_SUN_LIGHT_SHADOWS ];
		#else
			uniform sampler2D sunShadowMap[ NUM_SUN_LIGHT_SHADOWS ];
		#endif
		uniform mat4 sunShadowMatrix[ NUM_SUN_LIGHT_SHADOWS * SUN_LIGHT_CASCADES ];
		uniform vec4 sunShadowCascade[ NUM_SUN_LIGHT_SHADOWS * SUN_LIGHT_CASCADES ];
		varying vec4 vSunShadowWorldPosition;
		varying vec3 vSunShadowWorldNormal;
		struct SunLightShadow {
			float shadowIntensity;
			float shadowBias;
			float shadowNormalBias;
			float shadowRadius;
			vec2 shadowMapSize;
		};
		uniform SunLightShadow sunLightShadows[ NUM_SUN_LIGHT_SHADOWS ];
	#endif
	#if NUM_DIR_LIGHT_SHADOWS > 0
		#if defined( SHADOWMAP_TYPE_PCF )
			uniform sampler2DShadow directionalShadowMap[ NUM_DIR_LIGHT_SHADOWS ];
		#else
			uniform sampler2D directionalShadowMap[ NUM_DIR_LIGHT_SHADOWS ];
		#endif
		varying vec4 vDirectionalShadowCoord[ NUM_DIR_LIGHT_SHADOWS ];
		struct DirectionalLightShadow {
			float shadowIntensity;
			float shadowBias;
			float shadowNormalBias;
			float shadowRadius;
			vec2 shadowMapSize;
		};
		uniform DirectionalLightShadow directionalLightShadows[ NUM_DIR_LIGHT_SHADOWS ];
	#endif
	#if NUM_SPOT_LIGHT_SHADOWS > 0
		#if defined( SHADOWMAP_TYPE_PCF )
			uniform sampler2DShadow spotShadowMap[ NUM_SPOT_LIGHT_SHADOWS ];
		#else
			uniform sampler2D spotShadowMap[ NUM_SPOT_LIGHT_SHADOWS ];
		#endif
		struct SpotLightShadow {
			float shadowIntensity;
			float shadowBias;
			float shadowNormalBias;
			float shadowRadius;
			vec2 shadowMapSize;
		};
		uniform SpotLightShadow spotLightShadows[ NUM_SPOT_LIGHT_SHADOWS ];
	#endif
	#if NUM_POINT_LIGHT_SHADOWS > 0
		#if defined( SHADOWMAP_TYPE_PCF )
			uniform samplerCubeShadow pointShadowMap[ NUM_POINT_LIGHT_SHADOWS ];
		#elif defined( SHADOWMAP_TYPE_BASIC )
			uniform samplerCube pointShadowMap[ NUM_POINT_LIGHT_SHADOWS ];
		#endif
		varying vec4 vPointShadowCoord[ NUM_POINT_LIGHT_SHADOWS ];
		struct PointLightShadow {
			float shadowIntensity;
			float shadowBias;
			float shadowNormalBias;
			float shadowRadius;
			vec2 shadowMapSize;
			float shadowCameraNear;
			float shadowCameraFar;
		};
		uniform PointLightShadow pointLightShadows[ NUM_POINT_LIGHT_SHADOWS ];
	#endif
	#if defined( SHADOWMAP_TYPE_PCF )
		float interleavedGradientNoise( vec2 position ) {
			return fract( 52.9829189 * fract( dot( position, vec2( 0.06711056, 0.00583715 ) ) ) );
		}
		vec2 vogelDiskSample( int sampleIndex, int samplesCount, float phi ) {
			const float goldenAngle = 2.399963229728653;
			float r = sqrt( ( float( sampleIndex ) + 0.5 ) / float( samplesCount ) );
			float theta = float( sampleIndex ) * goldenAngle + phi;
			return vec2( cos( theta ), sin( theta ) ) * r;
		}
	#endif
	#if defined( SHADOWMAP_TYPE_PCF )
		float getShadow( sampler2DShadow shadowMap, vec2 shadowMapSize, float shadowIntensity, float shadowBias, float shadowRadius, vec4 shadowCoord ) {
			float shadow = 1.0;
			shadowCoord.xyz /= shadowCoord.w;
			shadowCoord.z += shadowBias;
			bool inFrustum = shadowCoord.x >= 0.0 && shadowCoord.x <= 1.0 && shadowCoord.y >= 0.0 && shadowCoord.y <= 1.0;
			bool frustumTest = inFrustum && shadowCoord.z <= 1.0;
			if ( frustumTest ) {
				vec2 texelSize = vec2( 1.0 ) / shadowMapSize;
				float radius = shadowRadius * texelSize.x;
				float phi = interleavedGradientNoise( gl_FragCoord.xy ) * PI2;
				shadow = (
					texture( shadowMap, vec3( shadowCoord.xy + vogelDiskSample( 0, 5, phi ) * radius, shadowCoord.z ) ) +
					texture( shadowMap, vec3( shadowCoord.xy + vogelDiskSample( 1, 5, phi ) * radius, shadowCoord.z ) ) +
					texture( shadowMap, vec3( shadowCoord.xy + vogelDiskSample( 2, 5, phi ) * radius, shadowCoord.z ) ) +
					texture( shadowMap, vec3( shadowCoord.xy + vogelDiskSample( 3, 5, phi ) * radius, shadowCoord.z ) ) +
					texture( shadowMap, vec3( shadowCoord.xy + vogelDiskSample( 4, 5, phi ) * radius, shadowCoord.z ) )
				) * 0.2;
			}
			return mix( 1.0, shadow, shadowIntensity );
		}
	#elif defined( SHADOWMAP_TYPE_VSM )
		float getShadow( sampler2D shadowMap, vec2 shadowMapSize, float shadowIntensity, float shadowBias, float shadowRadius, vec4 shadowCoord ) {
			float shadow = 1.0;
			shadowCoord.xyz /= shadowCoord.w;
			#ifdef USE_REVERSED_DEPTH_BUFFER
				shadowCoord.z -= shadowBias;
			#else
				shadowCoord.z += shadowBias;
			#endif
			bool inFrustum = shadowCoord.x >= 0.0 && shadowCoord.x <= 1.0 && shadowCoord.y >= 0.0 && shadowCoord.y <= 1.0;
			bool frustumTest = inFrustum && shadowCoord.z <= 1.0;
			if ( frustumTest ) {
				vec2 distribution = texture2D( shadowMap, shadowCoord.xy ).rg;
				float mean = distribution.x;
				float variance = distribution.y * distribution.y;
				#ifdef USE_REVERSED_DEPTH_BUFFER
					float hard_shadow = step( mean, shadowCoord.z );
				#else
					float hard_shadow = step( shadowCoord.z, mean );
				#endif
				
				if ( hard_shadow == 1.0 ) {
					shadow = 1.0;
				} else {
					variance = max( variance, 0.0000001 );
					float d = shadowCoord.z - mean;
					float p_max = variance / ( variance + d * d );
					p_max = clamp( ( p_max - 0.3 ) / 0.65, 0.0, 1.0 );
					shadow = max( hard_shadow, p_max );
				}
			}
			return mix( 1.0, shadow, shadowIntensity );
		}
	#else
		float getShadow( sampler2D shadowMap, vec2 shadowMapSize, float shadowIntensity, float shadowBias, float shadowRadius, vec4 shadowCoord ) {
			float shadow = 1.0;
			shadowCoord.xyz /= shadowCoord.w;
			#ifdef USE_REVERSED_DEPTH_BUFFER
				shadowCoord.z -= shadowBias;
			#else
				shadowCoord.z += shadowBias;
			#endif
			bool inFrustum = shadowCoord.x >= 0.0 && shadowCoord.x <= 1.0 && shadowCoord.y >= 0.0 && shadowCoord.y <= 1.0;
			bool frustumTest = inFrustum && shadowCoord.z <= 1.0;
			if ( frustumTest ) {
				float depth = texture2D( shadowMap, shadowCoord.xy ).r;
				#ifdef USE_REVERSED_DEPTH_BUFFER
					shadow = step( depth, shadowCoord.z );
				#else
					shadow = step( shadowCoord.z, depth );
				#endif
			}
			return mix( 1.0, shadow, shadowIntensity );
		}
	#endif
	#if NUM_SUN_LIGHT_SHADOWS > 0
		float getSunShadow(
			#if defined( SHADOWMAP_TYPE_PCF )
				sampler2DShadow shadowMap,
			#else
				sampler2D shadowMap,
			#endif
			SunLightShadow sunLightShadow,
			int shadowIndex
		) {
			vec4 shadowWorldPosition = vec4( vSunShadowWorldPosition.xyz + vSunShadowWorldNormal * sunLightShadow.shadowNormalBias, 1.0 );
			float viewDepth = vSunShadowWorldPosition.w;
			int cascadeOffset = shadowIndex * SUN_LIGHT_CASCADES;
			float shadow = 1.0;
			for ( int i = SUN_LIGHT_CASCADES - 1; i >= 0; i -- ) {
				vec4 cascade = sunShadowCascade[ cascadeOffset + i ];
				if ( viewDepth >= cascade.x && viewDepth < cascade.y ) {
					float cascadeShadow = getShadow(
						shadowMap,
						sunLightShadow.shadowMapSize,
						sunLightShadow.shadowIntensity,
						sunLightShadow.shadowBias,
						sunLightShadow.shadowRadius,
						sunShadowMatrix[ cascadeOffset + i ] * shadowWorldPosition
					);
					shadow = mix( cascadeShadow, shadow, smoothstep( cascade.z, cascade.y, viewDepth ) );
				}
			}
			return shadow;
		}
	#endif
	#if NUM_POINT_LIGHT_SHADOWS > 0
	#if defined( SHADOWMAP_TYPE_PCF )
	float getPointShadow( samplerCubeShadow shadowMap, vec2 shadowMapSize, float shadowIntensity, float shadowBias, float shadowRadius, vec4 shadowCoord, float shadowCameraNear, float shadowCameraFar ) {
		float shadow = 1.0;
		vec3 lightToPosition = shadowCoord.xyz;
		vec3 bd3D = normalize( lightToPosition );
		vec3 absVec = abs( lightToPosition );
		float viewSpaceZ = max( max( absVec.x, absVec.y ), absVec.z );
		if ( viewSpaceZ - shadowCameraFar <= 0.0 && viewSpaceZ - shadowCameraNear >= 0.0 ) {
			#ifdef USE_REVERSED_DEPTH_BUFFER
				float dp = ( shadowCameraNear * ( shadowCameraFar - viewSpaceZ ) ) / ( viewSpaceZ * ( shadowCameraFar - shadowCameraNear ) );
				dp -= shadowBias;
			#else
				float dp = ( shadowCameraFar * ( viewSpaceZ - shadowCameraNear ) ) / ( viewSpaceZ * ( shadowCameraFar - shadowCameraNear ) );
				dp += shadowBias;
			#endif
			float texelSize = shadowRadius / shadowMapSize.x;
			vec3 absDir = abs( bd3D );
			vec3 tangent = absDir.x > absDir.z ? vec3( 0.0, 1.0, 0.0 ) : vec3( 1.0, 0.0, 0.0 );
			tangent = normalize( cross( bd3D, tangent ) );
			vec3 bitangent = cross( bd3D, tangent );
			float phi = interleavedGradientNoise( gl_FragCoord.xy ) * PI2;
			vec2 sample0 = vogelDiskSample( 0, 5, phi );
			vec2 sample1 = vogelDiskSample( 1, 5, phi );
			vec2 sample2 = vogelDiskSample( 2, 5, phi );
			vec2 sample3 = vogelDiskSample( 3, 5, phi );
			vec2 sample4 = vogelDiskSample( 4, 5, phi );
			shadow = (
				texture( shadowMap, vec4( bd3D + ( tangent * sample0.x + bitangent * sample0.y ) * texelSize, dp ) ) +
				texture( shadowMap, vec4( bd3D + ( tangent * sample1.x + bitangent * sample1.y ) * texelSize, dp ) ) +
				texture( shadowMap, vec4( bd3D + ( tangent * sample2.x + bitangent * sample2.y ) * texelSize, dp ) ) +
				texture( shadowMap, vec4( bd3D + ( tangent * sample3.x + bitangent * sample3.y ) * texelSize, dp ) ) +
				texture( shadowMap, vec4( bd3D + ( tangent * sample4.x + bitangent * sample4.y ) * texelSize, dp ) )
			) * 0.2;
		}
		return mix( 1.0, shadow, shadowIntensity );
	}
	#elif defined( SHADOWMAP_TYPE_BASIC )
	float getPointShadow( samplerCube shadowMap, vec2 shadowMapSize, float shadowIntensity, float shadowBias, float shadowRadius, vec4 shadowCoord, float shadowCameraNear, float shadowCameraFar ) {
		float shadow = 1.0;
		vec3 lightToPosition = shadowCoord.xyz;
		vec3 absVec = abs( lightToPosition );
		float viewSpaceZ = max( max( absVec.x, absVec.y ), absVec.z );
		if ( viewSpaceZ - shadowCameraFar <= 0.0 && viewSpaceZ - shadowCameraNear >= 0.0 ) {
			float dp = ( shadowCameraFar * ( viewSpaceZ - shadowCameraNear ) ) / ( viewSpaceZ * ( shadowCameraFar - shadowCameraNear ) );
			dp += shadowBias;
			vec3 bd3D = normalize( lightToPosition );
			float depth = textureCube( shadowMap, bd3D ).r;
			#ifdef USE_REVERSED_DEPTH_BUFFER
				depth = 1.0 - depth;
			#endif
			shadow = step( dp, depth );
		}
		return mix( 1.0, shadow, shadowIntensity );
	}
	#endif
	#endif
#endif`,jg=`#if NUM_SPOT_LIGHT_COORDS > 0
	uniform mat4 spotLightMatrix[ NUM_SPOT_LIGHT_COORDS ];
	varying vec4 vSpotLightCoord[ NUM_SPOT_LIGHT_COORDS ];
#endif
#ifdef USE_SHADOWMAP
	#if NUM_SUN_LIGHT_SHADOWS > 0
		varying vec4 vSunShadowWorldPosition;
		varying vec3 vSunShadowWorldNormal;
	#endif
	#if NUM_DIR_LIGHT_SHADOWS > 0
		uniform mat4 directionalShadowMatrix[ NUM_DIR_LIGHT_SHADOWS ];
		varying vec4 vDirectionalShadowCoord[ NUM_DIR_LIGHT_SHADOWS ];
		struct DirectionalLightShadow {
			float shadowIntensity;
			float shadowBias;
			float shadowNormalBias;
			float shadowRadius;
			vec2 shadowMapSize;
		};
		uniform DirectionalLightShadow directionalLightShadows[ NUM_DIR_LIGHT_SHADOWS ];
	#endif
	#if NUM_SPOT_LIGHT_SHADOWS > 0
		struct SpotLightShadow {
			float shadowIntensity;
			float shadowBias;
			float shadowNormalBias;
			float shadowRadius;
			vec2 shadowMapSize;
		};
		uniform SpotLightShadow spotLightShadows[ NUM_SPOT_LIGHT_SHADOWS ];
	#endif
	#if NUM_POINT_LIGHT_SHADOWS > 0
		uniform mat4 pointShadowMatrix[ NUM_POINT_LIGHT_SHADOWS ];
		varying vec4 vPointShadowCoord[ NUM_POINT_LIGHT_SHADOWS ];
		struct PointLightShadow {
			float shadowIntensity;
			float shadowBias;
			float shadowNormalBias;
			float shadowRadius;
			vec2 shadowMapSize;
			float shadowCameraNear;
			float shadowCameraFar;
		};
		uniform PointLightShadow pointLightShadows[ NUM_POINT_LIGHT_SHADOWS ];
	#endif
#endif`,Qg=`#if ( defined( USE_SHADOWMAP ) && ( NUM_DIR_LIGHT_SHADOWS > 0 || NUM_SUN_LIGHT_SHADOWS > 0 || NUM_POINT_LIGHT_SHADOWS > 0 ) ) || ( NUM_SPOT_LIGHT_COORDS > 0 )
	#ifdef HAS_NORMAL
		vec3 shadowWorldNormal = transformNormalByInverseViewMatrix( transformedNormal, viewMatrix );
	#else
		vec3 shadowWorldNormal = vec3( 0.0 );
	#endif
	vec4 shadowWorldPosition;
#endif
#if defined( USE_SHADOWMAP )
	#if NUM_SUN_LIGHT_SHADOWS > 0
		vSunShadowWorldPosition = vec4( worldPosition.xyz, - mvPosition.z );
		vSunShadowWorldNormal = shadowWorldNormal;
	#endif
	#if NUM_DIR_LIGHT_SHADOWS > 0
		#pragma unroll_loop_start
		for ( int i = 0; i < NUM_DIR_LIGHT_SHADOWS; i ++ ) {
			shadowWorldPosition = worldPosition + vec4( shadowWorldNormal * directionalLightShadows[ i ].shadowNormalBias, 0 );
			vDirectionalShadowCoord[ i ] = directionalShadowMatrix[ i ] * shadowWorldPosition;
		}
		#pragma unroll_loop_end
	#endif
	#if NUM_POINT_LIGHT_SHADOWS > 0
		#pragma unroll_loop_start
		for ( int i = 0; i < NUM_POINT_LIGHT_SHADOWS; i ++ ) {
			shadowWorldPosition = worldPosition + vec4( shadowWorldNormal * pointLightShadows[ i ].shadowNormalBias, 0 );
			vPointShadowCoord[ i ] = pointShadowMatrix[ i ] * shadowWorldPosition;
		}
		#pragma unroll_loop_end
	#endif
#endif
#if NUM_SPOT_LIGHT_COORDS > 0
	#pragma unroll_loop_start
	for ( int i = 0; i < NUM_SPOT_LIGHT_COORDS; i ++ ) {
		shadowWorldPosition = worldPosition;
		#if ( defined( USE_SHADOWMAP ) && UNROLLED_LOOP_INDEX < NUM_SPOT_LIGHT_SHADOWS )
			shadowWorldPosition.xyz += shadowWorldNormal * spotLightShadows[ i ].shadowNormalBias;
		#endif
		vSpotLightCoord[ i ] = spotLightMatrix[ i ] * shadowWorldPosition;
	}
	#pragma unroll_loop_end
#endif`,t_=`float getShadowMask() {
	float shadow = 1.0;
	#ifdef USE_SHADOWMAP
	#if NUM_SUN_LIGHT_SHADOWS > 0
	SunLightShadow sunLight;
	#pragma unroll_loop_start
	for ( int i = 0; i < NUM_SUN_LIGHT_SHADOWS; i ++ ) {
		sunLight = sunLightShadows[ i ];
		shadow *= receiveShadow ? getSunShadow( sunShadowMap[ i ], sunLight, UNROLLED_LOOP_INDEX ) : 1.0;
	}
	#pragma unroll_loop_end
	#endif
	#if NUM_DIR_LIGHT_SHADOWS > 0
	DirectionalLightShadow directionalLight;
	#pragma unroll_loop_start
	for ( int i = 0; i < NUM_DIR_LIGHT_SHADOWS; i ++ ) {
		directionalLight = directionalLightShadows[ i ];
		shadow *= receiveShadow ? getShadow( directionalShadowMap[ i ], directionalLight.shadowMapSize, directionalLight.shadowIntensity, directionalLight.shadowBias, directionalLight.shadowRadius, vDirectionalShadowCoord[ i ] ) : 1.0;
	}
	#pragma unroll_loop_end
	#endif
	#if NUM_SPOT_LIGHT_SHADOWS > 0
	SpotLightShadow spotLight;
	#pragma unroll_loop_start
	for ( int i = 0; i < NUM_SPOT_LIGHT_SHADOWS; i ++ ) {
		spotLight = spotLightShadows[ i ];
		shadow *= receiveShadow ? getShadow( spotShadowMap[ i ], spotLight.shadowMapSize, spotLight.shadowIntensity, spotLight.shadowBias, spotLight.shadowRadius, vSpotLightCoord[ i ] ) : 1.0;
	}
	#pragma unroll_loop_end
	#endif
	#if NUM_POINT_LIGHT_SHADOWS > 0 && ( defined( SHADOWMAP_TYPE_PCF ) || defined( SHADOWMAP_TYPE_BASIC ) )
	PointLightShadow pointLight;
	#pragma unroll_loop_start
	for ( int i = 0; i < NUM_POINT_LIGHT_SHADOWS; i ++ ) {
		pointLight = pointLightShadows[ i ];
		shadow *= receiveShadow ? getPointShadow( pointShadowMap[ i ], pointLight.shadowMapSize, pointLight.shadowIntensity, pointLight.shadowBias, pointLight.shadowRadius, vPointShadowCoord[ i ], pointLight.shadowCameraNear, pointLight.shadowCameraFar ) : 1.0;
	}
	#pragma unroll_loop_end
	#endif
	#endif
	return shadow;
}`,e_=`#ifdef USE_SKINNING
	mat4 boneMatX = getBoneMatrix( skinIndex.x );
	mat4 boneMatY = getBoneMatrix( skinIndex.y );
	mat4 boneMatZ = getBoneMatrix( skinIndex.z );
	mat4 boneMatW = getBoneMatrix( skinIndex.w );
#endif`,n_=`#ifdef USE_SKINNING
	uniform mat4 bindMatrix;
	uniform mat4 bindMatrixInverse;
	uniform highp sampler2D boneTexture;
	mat4 getBoneMatrix( const in float i ) {
		int size = textureSize( boneTexture, 0 ).x;
		int j = int( i ) * 4;
		int x = j % size;
		int y = j / size;
		vec4 v1 = texelFetch( boneTexture, ivec2( x, y ), 0 );
		vec4 v2 = texelFetch( boneTexture, ivec2( x + 1, y ), 0 );
		vec4 v3 = texelFetch( boneTexture, ivec2( x + 2, y ), 0 );
		vec4 v4 = texelFetch( boneTexture, ivec2( x + 3, y ), 0 );
		return mat4( v1, v2, v3, v4 );
	}
#endif`,i_=`#ifdef USE_SKINNING
	vec4 skinVertex = bindMatrix * vec4( transformed, 1.0 );
	vec4 skinned = vec4( 0.0 );
	skinned += boneMatX * skinVertex * skinWeight.x;
	skinned += boneMatY * skinVertex * skinWeight.y;
	skinned += boneMatZ * skinVertex * skinWeight.z;
	skinned += boneMatW * skinVertex * skinWeight.w;
	transformed = ( bindMatrixInverse * skinned ).xyz;
#endif`,s_=`#ifdef USE_SKINNING
	mat4 skinMatrix = mat4( 0.0 );
	skinMatrix += skinWeight.x * boneMatX;
	skinMatrix += skinWeight.y * boneMatY;
	skinMatrix += skinWeight.z * boneMatZ;
	skinMatrix += skinWeight.w * boneMatW;
	skinMatrix = bindMatrixInverse * skinMatrix * bindMatrix;
	objectNormal = vec4( skinMatrix * vec4( objectNormal, 0.0 ) ).xyz;
	#ifdef USE_TANGENT
		objectTangent = vec4( skinMatrix * vec4( objectTangent, 0.0 ) ).xyz;
	#endif
#endif`,r_=`float specularStrength;
#ifdef USE_SPECULARMAP
	vec4 texelSpecular = texture2D( specularMap, vSpecularMapUv );
	specularStrength = texelSpecular.r;
#else
	specularStrength = 1.0;
#endif`,o_=`#ifdef USE_SPECULARMAP
	uniform sampler2D specularMap;
#endif`,a_=`#if defined( TONE_MAPPING )
	gl_FragColor.rgb = toneMapping( gl_FragColor.rgb );
#endif`,l_=`#ifndef saturate
#define saturate( a ) clamp( a, 0.0, 1.0 )
#endif
uniform float toneMappingExposure;
vec3 LinearToneMapping( vec3 color ) {
	return saturate( toneMappingExposure * color );
}
vec3 ReinhardToneMapping( vec3 color ) {
	color *= toneMappingExposure;
	return saturate( color / ( vec3( 1.0 ) + color ) );
}
vec3 CineonToneMapping( vec3 color ) {
	color *= toneMappingExposure;
	color = max( vec3( 0.0 ), color - 0.004 );
	return pow( ( color * ( 6.2 * color + 0.5 ) ) / ( color * ( 6.2 * color + 1.7 ) + 0.06 ), vec3( 2.2 ) );
}
vec3 RRTAndODTFit( vec3 v ) {
	vec3 a = v * ( v + 0.0245786 ) - 0.000090537;
	vec3 b = v * ( 0.983729 * v + 0.4329510 ) + 0.238081;
	return a / b;
}
vec3 ACESFilmicToneMapping( vec3 color ) {
	const mat3 ACESInputMat = mat3(
		vec3( 0.59719, 0.07600, 0.02840 ),		vec3( 0.35458, 0.90834, 0.13383 ),
		vec3( 0.04823, 0.01566, 0.83777 )
	);
	const mat3 ACESOutputMat = mat3(
		vec3(  1.60475, -0.10208, -0.00327 ),		vec3( -0.53108,  1.10813, -0.07276 ),
		vec3( -0.07367, -0.00605,  1.07602 )
	);
	color *= toneMappingExposure / 0.6;
	color = ACESInputMat * color;
	color = RRTAndODTFit( color );
	color = ACESOutputMat * color;
	return saturate( color );
}
const mat3 LINEAR_REC2020_TO_LINEAR_SRGB = mat3(
	vec3( 1.6605, - 0.1246, - 0.0182 ),
	vec3( - 0.5876, 1.1329, - 0.1006 ),
	vec3( - 0.0728, - 0.0083, 1.1187 )
);
const mat3 LINEAR_SRGB_TO_LINEAR_REC2020 = mat3(
	vec3( 0.6274, 0.0691, 0.0164 ),
	vec3( 0.3293, 0.9195, 0.0880 ),
	vec3( 0.0433, 0.0113, 0.8956 )
);
vec3 agxDefaultContrastApprox( vec3 x ) {
	vec3 x2 = x * x;
	vec3 x4 = x2 * x2;
	return + 15.5 * x4 * x2
		- 40.14 * x4 * x
		+ 31.96 * x4
		- 6.868 * x2 * x
		+ 0.4298 * x2
		+ 0.1191 * x
		- 0.00232;
}
vec3 AgXToneMapping( vec3 color ) {
	const mat3 AgXInsetMatrix = mat3(
		vec3( 0.856627153315983, 0.137318972929847, 0.11189821299995 ),
		vec3( 0.0951212405381588, 0.761241990602591, 0.0767994186031903 ),
		vec3( 0.0482516061458583, 0.101439036467562, 0.811302368396859 )
	);
	const mat3 AgXOutsetMatrix = mat3(
		vec3( 1.1271005818144368, - 0.1413297634984383, - 0.14132976349843826 ),
		vec3( - 0.11060664309660323, 1.157823702216272, - 0.11060664309660294 ),
		vec3( - 0.016493938717834573, - 0.016493938717834257, 1.2519364065950405 )
	);
	const float AgxMinEv = - 12.47393;	const float AgxMaxEv = 4.026069;
	color *= toneMappingExposure;
	color = LINEAR_SRGB_TO_LINEAR_REC2020 * color;
	color = AgXInsetMatrix * color;
	color = max( color, 1e-10 );	color = log2( color );
	color = ( color - AgxMinEv ) / ( AgxMaxEv - AgxMinEv );
	color = clamp( color, 0.0, 1.0 );
	color = agxDefaultContrastApprox( color );
	color = AgXOutsetMatrix * color;
	color = pow( max( vec3( 0.0 ), color ), vec3( 2.2 ) );
	color = LINEAR_REC2020_TO_LINEAR_SRGB * color;
	color = clamp( color, 0.0, 1.0 );
	return color;
}
vec3 NeutralToneMapping( vec3 color ) {
	const float StartCompression = 0.8 - 0.04;
	const float Desaturation = 0.15;
	color *= toneMappingExposure;
	float x = min( color.r, min( color.g, color.b ) );
	float offset = x < 0.08 ? x - 6.25 * x * x : 0.04;
	color -= offset;
	float peak = max( color.r, max( color.g, color.b ) );
	if ( peak < StartCompression ) return color;
	float d = 1. - StartCompression;
	float newPeak = 1. - d * d / ( peak + d - StartCompression );
	color *= newPeak / peak;
	float g = 1. - 1. / ( Desaturation * ( peak - newPeak ) + 1. );
	return mix( color, vec3( newPeak ), g );
}
vec3 CustomToneMapping( vec3 color ) { return color; }`,c_=`#ifdef USE_TRANSMISSION
	material.transmission = transmission;
	material.transmissionAlpha = 1.0;
	material.thickness = thickness;
	material.attenuationDistance = attenuationDistance;
	material.attenuationColor = attenuationColor;
	#ifdef USE_TRANSMISSIONMAP
		material.transmission *= texture2D( transmissionMap, vTransmissionMapUv ).r;
	#endif
	#ifdef USE_THICKNESSMAP
		material.thickness *= texture2D( thicknessMap, vThicknessMapUv ).g;
	#endif
	vec3 pos = vWorldPosition;
	vec3 v = normalize( cameraPosition - pos );
	vec3 n = transformNormalByInverseViewMatrix( normal, viewMatrix );
	vec4 transmitted = getIBLVolumeRefraction(
		n, v, material.roughness, material.diffuseContribution, material.specularColorBlended, material.specularF90,
		pos, modelMatrix, viewMatrix, projectionMatrix, material.dispersion, material.ior, material.thickness,
		material.attenuationColor, material.attenuationDistance );
	material.transmissionAlpha = mix( material.transmissionAlpha, transmitted.a, material.transmission );
	totalDiffuse = mix( totalDiffuse, transmitted.rgb, material.transmission );
#endif`,h_=`#ifdef USE_TRANSMISSION
	uniform float transmission;
	uniform float thickness;
	uniform float attenuationDistance;
	uniform vec3 attenuationColor;
	#ifdef USE_TRANSMISSIONMAP
		uniform sampler2D transmissionMap;
	#endif
	#ifdef USE_THICKNESSMAP
		uniform sampler2D thicknessMap;
	#endif
	uniform vec2 transmissionSamplerSize;
	uniform sampler2D transmissionSamplerMap;
	uniform mat4 modelMatrix;
	uniform mat4 projectionMatrix;
	varying vec3 vWorldPosition;
	float w0( float a ) {
		return ( 1.0 / 6.0 ) * ( a * ( a * ( - a + 3.0 ) - 3.0 ) + 1.0 );
	}
	float w1( float a ) {
		return ( 1.0 / 6.0 ) * ( a *  a * ( 3.0 * a - 6.0 ) + 4.0 );
	}
	float w2( float a ){
		return ( 1.0 / 6.0 ) * ( a * ( a * ( - 3.0 * a + 3.0 ) + 3.0 ) + 1.0 );
	}
	float w3( float a ) {
		return ( 1.0 / 6.0 ) * ( a * a * a );
	}
	float g0( float a ) {
		return w0( a ) + w1( a );
	}
	float g1( float a ) {
		return w2( a ) + w3( a );
	}
	float h0( float a ) {
		return - 1.0 + w1( a ) / ( w0( a ) + w1( a ) );
	}
	float h1( float a ) {
		return 1.0 + w3( a ) / ( w2( a ) + w3( a ) );
	}
	vec4 bicubic( sampler2D tex, vec2 uv, vec4 texelSize, float lod ) {
		uv = uv * texelSize.zw + 0.5;
		vec2 iuv = floor( uv );
		vec2 fuv = fract( uv );
		float g0x = g0( fuv.x );
		float g1x = g1( fuv.x );
		float h0x = h0( fuv.x );
		float h1x = h1( fuv.x );
		float h0y = h0( fuv.y );
		float h1y = h1( fuv.y );
		vec2 p0 = ( vec2( iuv.x + h0x, iuv.y + h0y ) - 0.5 ) * texelSize.xy;
		vec2 p1 = ( vec2( iuv.x + h1x, iuv.y + h0y ) - 0.5 ) * texelSize.xy;
		vec2 p2 = ( vec2( iuv.x + h0x, iuv.y + h1y ) - 0.5 ) * texelSize.xy;
		vec2 p3 = ( vec2( iuv.x + h1x, iuv.y + h1y ) - 0.5 ) * texelSize.xy;
		return g0( fuv.y ) * ( g0x * textureLod( tex, p0, lod ) + g1x * textureLod( tex, p1, lod ) ) +
			g1( fuv.y ) * ( g0x * textureLod( tex, p2, lod ) + g1x * textureLod( tex, p3, lod ) );
	}
	vec4 textureBicubic( sampler2D sampler, vec2 uv, float lod ) {
		vec2 fLodSize = vec2( textureSize( sampler, int( lod ) ) );
		vec2 cLodSize = vec2( textureSize( sampler, int( lod + 1.0 ) ) );
		vec2 fLodSizeInv = 1.0 / fLodSize;
		vec2 cLodSizeInv = 1.0 / cLodSize;
		vec4 fSample = bicubic( sampler, uv, vec4( fLodSizeInv, fLodSize ), floor( lod ) );
		vec4 cSample = bicubic( sampler, uv, vec4( cLodSizeInv, cLodSize ), ceil( lod ) );
		return mix( fSample, cSample, fract( lod ) );
	}
	vec3 getVolumeTransmissionRay( const in vec3 n, const in vec3 v, const in float thickness, const in float ior, const in mat4 modelMatrix ) {
		vec3 refractionVector = refract( - v, normalize( n ), 1.0 / ior );
		vec3 modelScale;
		modelScale.x = length( vec3( modelMatrix[ 0 ].xyz ) );
		modelScale.y = length( vec3( modelMatrix[ 1 ].xyz ) );
		modelScale.z = length( vec3( modelMatrix[ 2 ].xyz ) );
		return normalize( refractionVector ) * thickness * modelScale;
	}
	float applyIorToRoughness( const in float roughness, const in float ior ) {
		return roughness * clamp( ior * 2.0 - 2.0, 0.0, 1.0 );
	}
	vec4 getTransmissionSample( const in vec2 fragCoord, const in float roughness, const in float ior ) {
		float lod = log2( transmissionSamplerSize.x ) * applyIorToRoughness( roughness, ior );
		return textureBicubic( transmissionSamplerMap, fragCoord.xy, lod );
	}
	vec3 volumeAttenuation( const in float transmissionDistance, const in vec3 attenuationColor, const in float attenuationDistance ) {
		if ( isinf( attenuationDistance ) ) {
			return vec3( 1.0 );
		} else {
			vec3 attenuationCoefficient = -log( attenuationColor ) / attenuationDistance;
			vec3 transmittance = exp( - attenuationCoefficient * transmissionDistance );			return transmittance;
		}
	}
	vec4 getIBLVolumeRefraction( const in vec3 n, const in vec3 v, const in float roughness, const in vec3 diffuseColor,
		const in vec3 specularColor, const in float specularF90, const in vec3 position, const in mat4 modelMatrix,
		const in mat4 viewMatrix, const in mat4 projMatrix, const in float dispersion, const in float ior, const in float thickness,
		const in vec3 attenuationColor, const in float attenuationDistance ) {
		vec4 transmittedLight;
		vec3 transmittance;
		#ifdef USE_DISPERSION
			float halfSpread = ( ior - 1.0 ) * 0.025 * dispersion;
			vec3 iors = vec3( ior - halfSpread, ior, ior + halfSpread );
			for ( int i = 0; i < 3; i ++ ) {
				vec3 transmissionRay = getVolumeTransmissionRay( n, v, thickness, iors[ i ], modelMatrix );
				vec3 refractedRayExit = position + transmissionRay;
				vec4 ndcPos = projMatrix * viewMatrix * vec4( refractedRayExit, 1.0 );
				vec2 refractionCoords = ndcPos.xy / ndcPos.w;
				refractionCoords += 1.0;
				refractionCoords /= 2.0;
				vec4 transmissionSample = getTransmissionSample( refractionCoords, roughness, iors[ i ] );
				transmittedLight[ i ] = transmissionSample[ i ];
				transmittedLight.a += transmissionSample.a;
				transmittance[ i ] = diffuseColor[ i ] * volumeAttenuation( length( transmissionRay ), attenuationColor, attenuationDistance )[ i ];
			}
			transmittedLight.a /= 3.0;
		#else
			vec3 transmissionRay = getVolumeTransmissionRay( n, v, thickness, ior, modelMatrix );
			vec3 refractedRayExit = position + transmissionRay;
			vec4 ndcPos = projMatrix * viewMatrix * vec4( refractedRayExit, 1.0 );
			vec2 refractionCoords = ndcPos.xy / ndcPos.w;
			refractionCoords += 1.0;
			refractionCoords /= 2.0;
			transmittedLight = getTransmissionSample( refractionCoords, roughness, ior );
			transmittance = diffuseColor * volumeAttenuation( length( transmissionRay ), attenuationColor, attenuationDistance );
		#endif
		vec3 attenuatedColor = transmittance * transmittedLight.rgb;
		vec3 F = EnvironmentBRDF( n, v, specularColor, specularF90, roughness );
		float transmittanceFactor = ( transmittance.r + transmittance.g + transmittance.b ) / 3.0;
		return vec4( ( 1.0 - F ) * attenuatedColor, 1.0 - ( 1.0 - transmittedLight.a ) * transmittanceFactor );
	}
#endif`,u_=`#if defined( USE_UV ) || defined( USE_ANISOTROPY )
	varying vec2 vUv;
#endif
#ifdef USE_MAP
	varying vec2 vMapUv;
#endif
#ifdef USE_ALPHAMAP
	varying vec2 vAlphaMapUv;
#endif
#ifdef USE_LIGHTMAP
	varying vec2 vLightMapUv;
#endif
#ifdef USE_AOMAP
	varying vec2 vAoMapUv;
#endif
#ifdef USE_BUMPMAP
	varying vec2 vBumpMapUv;
#endif
#ifdef USE_NORMALMAP
	varying vec2 vNormalMapUv;
#endif
#ifdef USE_EMISSIVEMAP
	varying vec2 vEmissiveMapUv;
#endif
#ifdef USE_METALNESSMAP
	varying vec2 vMetalnessMapUv;
#endif
#ifdef USE_ROUGHNESSMAP
	varying vec2 vRoughnessMapUv;
#endif
#ifdef USE_ANISOTROPYMAP
	varying vec2 vAnisotropyMapUv;
#endif
#ifdef USE_CLEARCOATMAP
	varying vec2 vClearcoatMapUv;
#endif
#ifdef USE_CLEARCOAT_NORMALMAP
	varying vec2 vClearcoatNormalMapUv;
#endif
#ifdef USE_CLEARCOAT_ROUGHNESSMAP
	varying vec2 vClearcoatRoughnessMapUv;
#endif
#ifdef USE_IRIDESCENCEMAP
	varying vec2 vIridescenceMapUv;
#endif
#ifdef USE_IRIDESCENCE_THICKNESSMAP
	varying vec2 vIridescenceThicknessMapUv;
#endif
#ifdef USE_SHEEN_COLORMAP
	varying vec2 vSheenColorMapUv;
#endif
#ifdef USE_SHEEN_ROUGHNESSMAP
	varying vec2 vSheenRoughnessMapUv;
#endif
#ifdef USE_SPECULARMAP
	varying vec2 vSpecularMapUv;
#endif
#ifdef USE_SPECULAR_COLORMAP
	varying vec2 vSpecularColorMapUv;
#endif
#ifdef USE_SPECULAR_INTENSITYMAP
	varying vec2 vSpecularIntensityMapUv;
#endif
#ifdef USE_TRANSMISSIONMAP
	uniform mat3 transmissionMapTransform;
	varying vec2 vTransmissionMapUv;
#endif
#ifdef USE_THICKNESSMAP
	uniform mat3 thicknessMapTransform;
	varying vec2 vThicknessMapUv;
#endif`,d_=`#if defined( USE_UV ) || defined( USE_ANISOTROPY )
	varying vec2 vUv;
#endif
#ifdef USE_MAP
	uniform mat3 mapTransform;
	varying vec2 vMapUv;
#endif
#ifdef USE_ALPHAMAP
	uniform mat3 alphaMapTransform;
	varying vec2 vAlphaMapUv;
#endif
#ifdef USE_LIGHTMAP
	uniform mat3 lightMapTransform;
	varying vec2 vLightMapUv;
#endif
#ifdef USE_AOMAP
	uniform mat3 aoMapTransform;
	varying vec2 vAoMapUv;
#endif
#ifdef USE_BUMPMAP
	uniform mat3 bumpMapTransform;
	varying vec2 vBumpMapUv;
#endif
#ifdef USE_NORMALMAP
	uniform mat3 normalMapTransform;
	varying vec2 vNormalMapUv;
#endif
#ifdef USE_DISPLACEMENTMAP
	uniform mat3 displacementMapTransform;
	varying vec2 vDisplacementMapUv;
#endif
#ifdef USE_EMISSIVEMAP
	uniform mat3 emissiveMapTransform;
	varying vec2 vEmissiveMapUv;
#endif
#ifdef USE_METALNESSMAP
	uniform mat3 metalnessMapTransform;
	varying vec2 vMetalnessMapUv;
#endif
#ifdef USE_ROUGHNESSMAP
	uniform mat3 roughnessMapTransform;
	varying vec2 vRoughnessMapUv;
#endif
#ifdef USE_ANISOTROPYMAP
	uniform mat3 anisotropyMapTransform;
	varying vec2 vAnisotropyMapUv;
#endif
#ifdef USE_CLEARCOATMAP
	uniform mat3 clearcoatMapTransform;
	varying vec2 vClearcoatMapUv;
#endif
#ifdef USE_CLEARCOAT_NORMALMAP
	uniform mat3 clearcoatNormalMapTransform;
	varying vec2 vClearcoatNormalMapUv;
#endif
#ifdef USE_CLEARCOAT_ROUGHNESSMAP
	uniform mat3 clearcoatRoughnessMapTransform;
	varying vec2 vClearcoatRoughnessMapUv;
#endif
#ifdef USE_SHEEN_COLORMAP
	uniform mat3 sheenColorMapTransform;
	varying vec2 vSheenColorMapUv;
#endif
#ifdef USE_SHEEN_ROUGHNESSMAP
	uniform mat3 sheenRoughnessMapTransform;
	varying vec2 vSheenRoughnessMapUv;
#endif
#ifdef USE_IRIDESCENCEMAP
	uniform mat3 iridescenceMapTransform;
	varying vec2 vIridescenceMapUv;
#endif
#ifdef USE_IRIDESCENCE_THICKNESSMAP
	uniform mat3 iridescenceThicknessMapTransform;
	varying vec2 vIridescenceThicknessMapUv;
#endif
#ifdef USE_SPECULARMAP
	uniform mat3 specularMapTransform;
	varying vec2 vSpecularMapUv;
#endif
#ifdef USE_SPECULAR_COLORMAP
	uniform mat3 specularColorMapTransform;
	varying vec2 vSpecularColorMapUv;
#endif
#ifdef USE_SPECULAR_INTENSITYMAP
	uniform mat3 specularIntensityMapTransform;
	varying vec2 vSpecularIntensityMapUv;
#endif
#ifdef USE_TRANSMISSIONMAP
	uniform mat3 transmissionMapTransform;
	varying vec2 vTransmissionMapUv;
#endif
#ifdef USE_THICKNESSMAP
	uniform mat3 thicknessMapTransform;
	varying vec2 vThicknessMapUv;
#endif`,f_=`#if defined( USE_UV ) || defined( USE_ANISOTROPY )
	vUv = vec3( uv, 1 ).xy;
#endif
#ifdef USE_MAP
	vMapUv = ( mapTransform * vec3( MAP_UV, 1 ) ).xy;
#endif
#ifdef USE_ALPHAMAP
	vAlphaMapUv = ( alphaMapTransform * vec3( ALPHAMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_LIGHTMAP
	vLightMapUv = ( lightMapTransform * vec3( LIGHTMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_AOMAP
	vAoMapUv = ( aoMapTransform * vec3( AOMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_BUMPMAP
	vBumpMapUv = ( bumpMapTransform * vec3( BUMPMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_NORMALMAP
	vNormalMapUv = ( normalMapTransform * vec3( NORMALMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_DISPLACEMENTMAP
	vDisplacementMapUv = ( displacementMapTransform * vec3( DISPLACEMENTMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_EMISSIVEMAP
	vEmissiveMapUv = ( emissiveMapTransform * vec3( EMISSIVEMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_METALNESSMAP
	vMetalnessMapUv = ( metalnessMapTransform * vec3( METALNESSMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_ROUGHNESSMAP
	vRoughnessMapUv = ( roughnessMapTransform * vec3( ROUGHNESSMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_ANISOTROPYMAP
	vAnisotropyMapUv = ( anisotropyMapTransform * vec3( ANISOTROPYMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_CLEARCOATMAP
	vClearcoatMapUv = ( clearcoatMapTransform * vec3( CLEARCOATMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_CLEARCOAT_NORMALMAP
	vClearcoatNormalMapUv = ( clearcoatNormalMapTransform * vec3( CLEARCOAT_NORMALMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_CLEARCOAT_ROUGHNESSMAP
	vClearcoatRoughnessMapUv = ( clearcoatRoughnessMapTransform * vec3( CLEARCOAT_ROUGHNESSMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_IRIDESCENCEMAP
	vIridescenceMapUv = ( iridescenceMapTransform * vec3( IRIDESCENCEMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_IRIDESCENCE_THICKNESSMAP
	vIridescenceThicknessMapUv = ( iridescenceThicknessMapTransform * vec3( IRIDESCENCE_THICKNESSMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_SHEEN_COLORMAP
	vSheenColorMapUv = ( sheenColorMapTransform * vec3( SHEEN_COLORMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_SHEEN_ROUGHNESSMAP
	vSheenRoughnessMapUv = ( sheenRoughnessMapTransform * vec3( SHEEN_ROUGHNESSMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_SPECULARMAP
	vSpecularMapUv = ( specularMapTransform * vec3( SPECULARMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_SPECULAR_COLORMAP
	vSpecularColorMapUv = ( specularColorMapTransform * vec3( SPECULAR_COLORMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_SPECULAR_INTENSITYMAP
	vSpecularIntensityMapUv = ( specularIntensityMapTransform * vec3( SPECULAR_INTENSITYMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_TRANSMISSIONMAP
	vTransmissionMapUv = ( transmissionMapTransform * vec3( TRANSMISSIONMAP_UV, 1 ) ).xy;
#endif
#ifdef USE_THICKNESSMAP
	vThicknessMapUv = ( thicknessMapTransform * vec3( THICKNESSMAP_UV, 1 ) ).xy;
#endif`,p_=`#if defined( USE_ENVMAP ) || defined( DISTANCE ) || defined ( USE_SHADOWMAP ) || defined ( USE_TRANSMISSION ) || NUM_SPOT_LIGHT_COORDS > 0
	vec4 worldPosition = vec4( transformed, 1.0 );
	#ifdef USE_BATCHING
		worldPosition = batchingMatrix * worldPosition;
	#endif
	#ifdef USE_INSTANCING
		worldPosition = instanceMatrix * worldPosition;
	#endif
	worldPosition = modelMatrix * worldPosition;
#endif`,m_=`varying vec2 vUv;
uniform mat3 uvTransform;
void main() {
	vUv = ( uvTransform * vec3( uv, 1 ) ).xy;
	gl_Position = vec4( position.xy, 1.0, 1.0 );
}`,g_=`uniform sampler2D t2D;
uniform float backgroundIntensity;
varying vec2 vUv;
void main() {
	vec4 texColor = texture2D( t2D, vUv );
	#ifdef DECODE_VIDEO_TEXTURE
		texColor = vec4( mix( pow( texColor.rgb * 0.9478672986 + vec3( 0.0521327014 ), vec3( 2.4 ) ), texColor.rgb * 0.0773993808, vec3( lessThanEqual( texColor.rgb, vec3( 0.04045 ) ) ) ), texColor.w );
	#endif
	texColor.rgb *= backgroundIntensity;
	gl_FragColor = texColor;
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
}`,__=`varying vec3 vWorldDirection;
#include <common>
void main() {
	vWorldDirection = transformDirection( position, modelMatrix );
	#include <begin_vertex>
	#include <project_vertex>
	gl_Position.z = gl_Position.w;
}`,x_=`#ifdef ENVMAP_TYPE_CUBE
	uniform samplerCube envMap;
#elif defined( ENVMAP_TYPE_CUBE_UV )
	uniform sampler2D envMap;
#endif
uniform float backgroundBlurriness;
uniform float backgroundIntensity;
uniform mat3 backgroundRotation;
varying vec3 vWorldDirection;
#include <cube_uv_reflection_fragment>
void main() {
	#ifdef ENVMAP_TYPE_CUBE
		vec4 texColor = textureCube( envMap, backgroundRotation * vWorldDirection );
	#elif defined( ENVMAP_TYPE_CUBE_UV )
		vec4 texColor = textureCubeUV( envMap, backgroundRotation * vWorldDirection, backgroundBlurriness );
	#else
		vec4 texColor = vec4( 0.0, 0.0, 0.0, 1.0 );
	#endif
	texColor.rgb *= backgroundIntensity;
	gl_FragColor = texColor;
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
}`,y_=`varying vec3 vWorldDirection;
#include <common>
void main() {
	vWorldDirection = transformDirection( position, modelMatrix );
	#include <begin_vertex>
	#include <project_vertex>
	gl_Position.z = gl_Position.w;
}`,v_=`uniform samplerCube tCube;
uniform float tFlip;
uniform float opacity;
varying vec3 vWorldDirection;
void main() {
	vec4 texColor = textureCube( tCube, vec3( tFlip * vWorldDirection.x, vWorldDirection.yz ) );
	gl_FragColor = texColor;
	gl_FragColor.a *= opacity;
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
}`,M_=`#include <common>
#include <batching_pars_vertex>
#include <uv_pars_vertex>
#include <displacementmap_pars_vertex>
#include <morphtarget_pars_vertex>
#include <skinning_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <clipping_planes_pars_vertex>
varying vec2 vHighPrecisionZW;
void main() {
	#include <uv_vertex>
	#include <batching_vertex>
	#include <skinbase_vertex>
	#include <morphinstance_vertex>
	#ifdef USE_DISPLACEMENTMAP
		#include <beginnormal_vertex>
		#include <morphnormal_vertex>
		#include <skinnormal_vertex>
	#endif
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <skinning_vertex>
	#include <displacementmap_vertex>
	#include <project_vertex>
	#include <logdepthbuf_vertex>
	#include <clipping_planes_vertex>
	vHighPrecisionZW = gl_Position.zw;
}`,S_=`#if DEPTH_PACKING == 3200
	uniform float opacity;
#endif
#include <common>
#include <packing>
#include <uv_pars_fragment>
#include <map_pars_fragment>
#include <alphamap_pars_fragment>
#include <alphatest_pars_fragment>
#include <alphahash_pars_fragment>
#include <logdepthbuf_pars_fragment>
#include <clipping_planes_pars_fragment>
varying vec2 vHighPrecisionZW;
void main() {
	vec4 diffuseColor = vec4( 1.0 );
	#include <clipping_planes_fragment>
	#if DEPTH_PACKING == 3200
		diffuseColor.a = opacity;
	#endif
	#include <map_fragment>
	#include <alphamap_fragment>
	#include <alphatest_fragment>
	#include <alphahash_fragment>
	#include <logdepthbuf_fragment>
	#ifdef USE_REVERSED_DEPTH_BUFFER
		float fragCoordZ = vHighPrecisionZW[ 0 ] / vHighPrecisionZW[ 1 ];
	#else
		float fragCoordZ = 0.5 * vHighPrecisionZW[ 0 ] / vHighPrecisionZW[ 1 ] + 0.5;
	#endif
	#if DEPTH_PACKING == 3200
		gl_FragColor = vec4( vec3( 1.0 - fragCoordZ ), opacity );
	#elif DEPTH_PACKING == 3201
		gl_FragColor = packDepthToRGBA( fragCoordZ );
	#elif DEPTH_PACKING == 3202
		gl_FragColor = vec4( packDepthToRGB( fragCoordZ ), 1.0 );
	#elif DEPTH_PACKING == 3203
		gl_FragColor = vec4( packDepthToRG( fragCoordZ ), 0.0, 1.0 );
	#endif
}`,b_=`#define DISTANCE
varying vec3 vWorldPosition;
#include <common>
#include <batching_pars_vertex>
#include <uv_pars_vertex>
#include <displacementmap_pars_vertex>
#include <morphtarget_pars_vertex>
#include <skinning_pars_vertex>
#include <clipping_planes_pars_vertex>
void main() {
	#include <uv_vertex>
	#include <batching_vertex>
	#include <skinbase_vertex>
	#include <morphinstance_vertex>
	#ifdef USE_DISPLACEMENTMAP
		#include <beginnormal_vertex>
		#include <morphnormal_vertex>
		#include <skinnormal_vertex>
	#endif
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <skinning_vertex>
	#include <displacementmap_vertex>
	#include <project_vertex>
	#include <worldpos_vertex>
	#include <clipping_planes_vertex>
	vWorldPosition = worldPosition.xyz;
}`,E_=`#define DISTANCE
uniform vec3 referencePosition;
uniform float nearDistance;
uniform float farDistance;
varying vec3 vWorldPosition;
#include <common>
#include <uv_pars_fragment>
#include <map_pars_fragment>
#include <alphamap_pars_fragment>
#include <alphatest_pars_fragment>
#include <alphahash_pars_fragment>
#include <clipping_planes_pars_fragment>
void main() {
	vec4 diffuseColor = vec4( 1.0 );
	#include <clipping_planes_fragment>
	#include <map_fragment>
	#include <alphamap_fragment>
	#include <alphatest_fragment>
	#include <alphahash_fragment>
	float dist = length( vWorldPosition - referencePosition );
	dist = ( dist - nearDistance ) / ( farDistance - nearDistance );
	dist = saturate( dist );
	gl_FragColor = vec4( dist, 0.0, 0.0, 1.0 );
}`,T_=`varying vec3 vWorldDirection;
#include <common>
void main() {
	vWorldDirection = transformDirection( position, modelMatrix );
	#include <begin_vertex>
	#include <project_vertex>
}`,w_=`uniform sampler2D tEquirect;
varying vec3 vWorldDirection;
#include <common>
void main() {
	vec3 direction = normalize( vWorldDirection );
	vec2 sampleUV = equirectUv( direction );
	gl_FragColor = texture2D( tEquirect, sampleUV );
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
}`,A_=`uniform float scale;
attribute float lineDistance;
varying float vLineDistance;
#include <common>
#include <uv_pars_vertex>
#include <color_pars_vertex>
#include <fog_pars_vertex>
#include <morphtarget_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <clipping_planes_pars_vertex>
void main() {
	vLineDistance = scale * lineDistance;
	#include <uv_vertex>
	#include <color_vertex>
	#include <morphinstance_vertex>
	#include <morphcolor_vertex>
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <project_vertex>
	#include <logdepthbuf_vertex>
	#include <clipping_planes_vertex>
	#include <fog_vertex>
}`,R_=`uniform vec3 diffuse;
uniform float opacity;
uniform float dashSize;
uniform float totalSize;
varying float vLineDistance;
#include <common>
#include <color_pars_fragment>
#include <uv_pars_fragment>
#include <map_pars_fragment>
#include <fog_pars_fragment>
#include <logdepthbuf_pars_fragment>
#include <clipping_planes_pars_fragment>
void main() {
	vec4 diffuseColor = vec4( diffuse, opacity );
	#include <clipping_planes_fragment>
	if ( mod( vLineDistance, totalSize ) > dashSize ) {
		discard;
	}
	vec3 outgoingLight = vec3( 0.0 );
	#include <logdepthbuf_fragment>
	#include <map_fragment>
	#include <color_fragment>
	outgoingLight = diffuseColor.rgb;
	#include <opaque_fragment>
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
	#include <fog_fragment>
	#include <premultiplied_alpha_fragment>
}`,C_=`#include <common>
#include <batching_pars_vertex>
#include <uv_pars_vertex>
#include <envmap_pars_vertex>
#include <color_pars_vertex>
#include <fog_pars_vertex>
#include <morphtarget_pars_vertex>
#include <skinning_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <clipping_planes_pars_vertex>
void main() {
	#include <uv_vertex>
	#include <color_vertex>
	#include <morphinstance_vertex>
	#include <morphcolor_vertex>
	#include <batching_vertex>
	#if defined ( USE_ENVMAP ) || defined ( USE_SKINNING )
		#include <beginnormal_vertex>
		#include <morphnormal_vertex>
		#include <skinbase_vertex>
		#include <skinnormal_vertex>
		#include <defaultnormal_vertex>
	#endif
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <skinning_vertex>
	#include <project_vertex>
	#include <logdepthbuf_vertex>
	#include <clipping_planes_vertex>
	#include <worldpos_vertex>
	#include <envmap_vertex>
	#include <fog_vertex>
}`,P_=`uniform vec3 diffuse;
uniform float opacity;
#ifndef FLAT_SHADED
	varying vec3 vNormal;
#endif
#include <common>
#include <dithering_pars_fragment>
#include <color_pars_fragment>
#include <uv_pars_fragment>
#include <map_pars_fragment>
#include <alphamap_pars_fragment>
#include <alphatest_pars_fragment>
#include <alphahash_pars_fragment>
#include <aomap_pars_fragment>
#include <lightmap_pars_fragment>
#include <envmap_common_pars_fragment>
#include <envmap_pars_fragment>
#include <fog_pars_fragment>
#include <specularmap_pars_fragment>
#include <logdepthbuf_pars_fragment>
#include <clipping_planes_pars_fragment>
void main() {
	vec4 diffuseColor = vec4( diffuse, opacity );
	#include <clipping_planes_fragment>
	#include <logdepthbuf_fragment>
	#include <map_fragment>
	#include <color_fragment>
	#include <alphamap_fragment>
	#include <alphatest_fragment>
	#include <alphahash_fragment>
	#include <specularmap_fragment>
	ReflectedLight reflectedLight = ReflectedLight( vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ) );
	#ifdef USE_LIGHTMAP
		vec4 lightMapTexel = texture2D( lightMap, vLightMapUv );
		reflectedLight.indirectDiffuse += lightMapTexel.rgb * lightMapIntensity * RECIPROCAL_PI;
	#else
		reflectedLight.indirectDiffuse += vec3( 1.0 );
	#endif
	#include <aomap_fragment>
	reflectedLight.indirectDiffuse *= diffuseColor.rgb;
	vec3 outgoingLight = reflectedLight.indirectDiffuse;
	#include <envmap_fragment>
	#include <opaque_fragment>
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
	#include <fog_fragment>
	#include <premultiplied_alpha_fragment>
	#include <dithering_fragment>
}`,I_=`#define LAMBERT
varying vec3 vViewPosition;
#include <common>
#include <batching_pars_vertex>
#include <uv_pars_vertex>
#include <displacementmap_pars_vertex>
#include <envmap_pars_vertex>
#include <color_pars_vertex>
#include <fog_pars_vertex>
#include <normal_pars_vertex>
#include <morphtarget_pars_vertex>
#include <skinning_pars_vertex>
#include <shadowmap_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <clipping_planes_pars_vertex>
void main() {
	#include <uv_vertex>
	#include <color_vertex>
	#include <morphinstance_vertex>
	#include <morphcolor_vertex>
	#include <batching_vertex>
	#include <beginnormal_vertex>
	#include <morphnormal_vertex>
	#include <skinbase_vertex>
	#include <skinnormal_vertex>
	#include <defaultnormal_vertex>
	#include <normal_vertex>
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <skinning_vertex>
	#include <displacementmap_vertex>
	#include <project_vertex>
	#include <logdepthbuf_vertex>
	#include <clipping_planes_vertex>
	vViewPosition = - mvPosition.xyz;
	#include <worldpos_vertex>
	#include <envmap_vertex>
	#include <shadowmap_vertex>
	#include <fog_vertex>
}`,L_=`#define LAMBERT
uniform vec3 diffuse;
uniform vec3 emissive;
uniform float opacity;
#include <common>
#include <dithering_pars_fragment>
#include <color_pars_fragment>
#include <uv_pars_fragment>
#include <map_pars_fragment>
#include <alphamap_pars_fragment>
#include <alphatest_pars_fragment>
#include <alphahash_pars_fragment>
#include <aomap_pars_fragment>
#include <lightmap_pars_fragment>
#include <emissivemap_pars_fragment>
#include <cube_uv_reflection_fragment>
#include <envmap_common_pars_fragment>
#include <envmap_pars_fragment>
#include <envmap_physical_pars_fragment>
#include <fog_pars_fragment>
#include <bsdfs>
#include <lights_pars_begin>
#include <normal_pars_fragment>
#include <lights_lambert_pars_fragment>
#include <shadowmap_pars_fragment>
#include <bumpmap_pars_fragment>
#include <normalmap_pars_fragment>
#include <specularmap_pars_fragment>
#include <logdepthbuf_pars_fragment>
#include <clipping_planes_pars_fragment>
void main() {
	vec4 diffuseColor = vec4( diffuse, opacity );
	#include <clipping_planes_fragment>
	ReflectedLight reflectedLight = ReflectedLight( vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ) );
	vec3 totalEmissiveRadiance = emissive;
	#include <logdepthbuf_fragment>
	#include <map_fragment>
	#include <color_fragment>
	#include <alphamap_fragment>
	#include <alphatest_fragment>
	#include <alphahash_fragment>
	#include <specularmap_fragment>
	#include <normal_fragment_begin>
	#include <normal_fragment_maps>
	#include <emissivemap_fragment>
	#include <lights_lambert_fragment>
	#include <lights_fragment_begin>
	#include <lights_fragment_maps>
	#include <lights_fragment_end>
	#include <aomap_fragment>
	vec3 outgoingLight = reflectedLight.directDiffuse + reflectedLight.indirectDiffuse + totalEmissiveRadiance;
	#include <envmap_fragment>
	#include <opaque_fragment>
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
	#include <fog_fragment>
	#include <premultiplied_alpha_fragment>
	#include <dithering_fragment>
}`,D_=`#define MATCAP
varying vec3 vViewPosition;
#include <common>
#include <batching_pars_vertex>
#include <uv_pars_vertex>
#include <color_pars_vertex>
#include <displacementmap_pars_vertex>
#include <fog_pars_vertex>
#include <normal_pars_vertex>
#include <morphtarget_pars_vertex>
#include <skinning_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <clipping_planes_pars_vertex>
void main() {
	#include <uv_vertex>
	#include <color_vertex>
	#include <morphinstance_vertex>
	#include <morphcolor_vertex>
	#include <batching_vertex>
	#include <beginnormal_vertex>
	#include <morphnormal_vertex>
	#include <skinbase_vertex>
	#include <skinnormal_vertex>
	#include <defaultnormal_vertex>
	#include <normal_vertex>
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <skinning_vertex>
	#include <displacementmap_vertex>
	#include <project_vertex>
	#include <logdepthbuf_vertex>
	#include <clipping_planes_vertex>
	#include <fog_vertex>
	vViewPosition = - mvPosition.xyz;
}`,U_=`#define MATCAP
uniform vec3 diffuse;
uniform float opacity;
uniform sampler2D matcap;
varying vec3 vViewPosition;
#include <common>
#include <dithering_pars_fragment>
#include <color_pars_fragment>
#include <uv_pars_fragment>
#include <map_pars_fragment>
#include <alphamap_pars_fragment>
#include <alphatest_pars_fragment>
#include <alphahash_pars_fragment>
#include <fog_pars_fragment>
#include <normal_pars_fragment>
#include <bumpmap_pars_fragment>
#include <normalmap_pars_fragment>
#include <logdepthbuf_pars_fragment>
#include <clipping_planes_pars_fragment>
void main() {
	vec4 diffuseColor = vec4( diffuse, opacity );
	#include <clipping_planes_fragment>
	#include <logdepthbuf_fragment>
	#include <map_fragment>
	#include <color_fragment>
	#include <alphamap_fragment>
	#include <alphatest_fragment>
	#include <alphahash_fragment>
	#include <normal_fragment_begin>
	#include <normal_fragment_maps>
	vec3 viewDir = normalize( vViewPosition );
	vec3 x = normalize( vec3( viewDir.z, 0.0, - viewDir.x ) );
	vec3 y = cross( viewDir, x );
	vec2 uv = vec2( dot( x, normal ), dot( y, normal ) ) * 0.495 + 0.5;
	#ifdef USE_MATCAP
		vec4 matcapColor = texture2D( matcap, uv );
	#else
		vec4 matcapColor = vec4( vec3( mix( 0.2, 0.8, uv.y ) ), 1.0 );
	#endif
	vec3 outgoingLight = diffuseColor.rgb * matcapColor.rgb;
	#include <opaque_fragment>
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
	#include <fog_fragment>
	#include <premultiplied_alpha_fragment>
	#include <dithering_fragment>
}`,N_=`#define NORMAL
#if defined( FLAT_SHADED ) || defined( USE_BUMPMAP ) || defined( USE_NORMALMAP_TANGENTSPACE )
	varying vec3 vViewPosition;
#endif
#include <common>
#include <batching_pars_vertex>
#include <uv_pars_vertex>
#include <displacementmap_pars_vertex>
#include <normal_pars_vertex>
#include <morphtarget_pars_vertex>
#include <skinning_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <clipping_planes_pars_vertex>
void main() {
	#include <uv_vertex>
	#include <batching_vertex>
	#include <beginnormal_vertex>
	#include <morphinstance_vertex>
	#include <morphnormal_vertex>
	#include <skinbase_vertex>
	#include <skinnormal_vertex>
	#include <defaultnormal_vertex>
	#include <normal_vertex>
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <skinning_vertex>
	#include <displacementmap_vertex>
	#include <project_vertex>
	#include <logdepthbuf_vertex>
	#include <clipping_planes_vertex>
#if defined( FLAT_SHADED ) || defined( USE_BUMPMAP ) || defined( USE_NORMALMAP_TANGENTSPACE )
	vViewPosition = - mvPosition.xyz;
#endif
}`,F_=`#define NORMAL
uniform float opacity;
#if defined( FLAT_SHADED ) || defined( USE_BUMPMAP ) || defined( USE_NORMALMAP_TANGENTSPACE )
	varying vec3 vViewPosition;
#endif
#include <uv_pars_fragment>
#include <normal_pars_fragment>
#include <bumpmap_pars_fragment>
#include <normalmap_pars_fragment>
#include <logdepthbuf_pars_fragment>
#include <clipping_planes_pars_fragment>
void main() {
	vec4 diffuseColor = vec4( 0.0, 0.0, 0.0, opacity );
	#include <clipping_planes_fragment>
	#include <logdepthbuf_fragment>
	#include <normal_fragment_begin>
	#include <normal_fragment_maps>
	gl_FragColor = vec4( normalize( normal ) * 0.5 + 0.5, diffuseColor.a );
	#ifdef OPAQUE
		gl_FragColor.a = 1.0;
	#endif
}`,O_=`#define PHONG
varying vec3 vViewPosition;
#include <common>
#include <batching_pars_vertex>
#include <uv_pars_vertex>
#include <displacementmap_pars_vertex>
#include <envmap_pars_vertex>
#include <color_pars_vertex>
#include <fog_pars_vertex>
#include <normal_pars_vertex>
#include <morphtarget_pars_vertex>
#include <skinning_pars_vertex>
#include <shadowmap_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <clipping_planes_pars_vertex>
void main() {
	#include <uv_vertex>
	#include <color_vertex>
	#include <morphcolor_vertex>
	#include <batching_vertex>
	#include <beginnormal_vertex>
	#include <morphinstance_vertex>
	#include <morphnormal_vertex>
	#include <skinbase_vertex>
	#include <skinnormal_vertex>
	#include <defaultnormal_vertex>
	#include <normal_vertex>
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <skinning_vertex>
	#include <displacementmap_vertex>
	#include <project_vertex>
	#include <logdepthbuf_vertex>
	#include <clipping_planes_vertex>
	vViewPosition = - mvPosition.xyz;
	#include <worldpos_vertex>
	#include <envmap_vertex>
	#include <shadowmap_vertex>
	#include <fog_vertex>
}`,B_=`#define PHONG
uniform vec3 diffuse;
uniform vec3 emissive;
uniform vec3 specular;
uniform float shininess;
uniform float opacity;
#include <common>
#include <dithering_pars_fragment>
#include <color_pars_fragment>
#include <uv_pars_fragment>
#include <map_pars_fragment>
#include <alphamap_pars_fragment>
#include <alphatest_pars_fragment>
#include <alphahash_pars_fragment>
#include <aomap_pars_fragment>
#include <lightmap_pars_fragment>
#include <emissivemap_pars_fragment>
#include <cube_uv_reflection_fragment>
#include <envmap_common_pars_fragment>
#include <envmap_pars_fragment>
#include <envmap_physical_pars_fragment>
#include <fog_pars_fragment>
#include <bsdfs>
#include <lights_pars_begin>
#include <normal_pars_fragment>
#include <lights_phong_pars_fragment>
#include <shadowmap_pars_fragment>
#include <bumpmap_pars_fragment>
#include <normalmap_pars_fragment>
#include <specularmap_pars_fragment>
#include <logdepthbuf_pars_fragment>
#include <clipping_planes_pars_fragment>
void main() {
	vec4 diffuseColor = vec4( diffuse, opacity );
	#include <clipping_planes_fragment>
	ReflectedLight reflectedLight = ReflectedLight( vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ) );
	vec3 totalEmissiveRadiance = emissive;
	#include <logdepthbuf_fragment>
	#include <map_fragment>
	#include <color_fragment>
	#include <alphamap_fragment>
	#include <alphatest_fragment>
	#include <alphahash_fragment>
	#include <specularmap_fragment>
	#include <normal_fragment_begin>
	#include <normal_fragment_maps>
	#include <emissivemap_fragment>
	#include <lights_phong_fragment>
	#include <lights_fragment_begin>
	#include <lights_fragment_maps>
	#include <lights_fragment_end>
	#include <aomap_fragment>
	vec3 outgoingLight = reflectedLight.directDiffuse + reflectedLight.indirectDiffuse + reflectedLight.directSpecular + reflectedLight.indirectSpecular + totalEmissiveRadiance;
	#include <envmap_fragment>
	#include <opaque_fragment>
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
	#include <fog_fragment>
	#include <premultiplied_alpha_fragment>
	#include <dithering_fragment>
}`,z_=`#define STANDARD
varying vec3 vViewPosition;
#ifdef USE_TRANSMISSION
	varying vec3 vWorldPosition;
#endif
#include <common>
#include <batching_pars_vertex>
#include <uv_pars_vertex>
#include <displacementmap_pars_vertex>
#include <color_pars_vertex>
#include <fog_pars_vertex>
#include <normal_pars_vertex>
#include <morphtarget_pars_vertex>
#include <skinning_pars_vertex>
#include <shadowmap_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <clipping_planes_pars_vertex>
void main() {
	#include <uv_vertex>
	#include <color_vertex>
	#include <morphinstance_vertex>
	#include <morphcolor_vertex>
	#include <batching_vertex>
	#include <beginnormal_vertex>
	#include <morphnormal_vertex>
	#include <skinbase_vertex>
	#include <skinnormal_vertex>
	#include <defaultnormal_vertex>
	#include <normal_vertex>
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <skinning_vertex>
	#include <displacementmap_vertex>
	#include <project_vertex>
	#include <logdepthbuf_vertex>
	#include <clipping_planes_vertex>
	vViewPosition = - mvPosition.xyz;
	#include <worldpos_vertex>
	#include <shadowmap_vertex>
	#include <fog_vertex>
#ifdef USE_TRANSMISSION
	vWorldPosition = worldPosition.xyz;
#endif
}`,k_=`#define STANDARD
#ifdef PHYSICAL
	#define IOR
	#define USE_SPECULAR
#endif
uniform vec3 diffuse;
uniform vec3 emissive;
uniform float roughness;
uniform float metalness;
uniform float opacity;
#ifdef IOR
	uniform float ior;
#endif
#ifdef USE_SPECULAR
	uniform float specularIntensity;
	uniform vec3 specularColor;
	#ifdef USE_SPECULAR_COLORMAP
		uniform sampler2D specularColorMap;
	#endif
	#ifdef USE_SPECULAR_INTENSITYMAP
		uniform sampler2D specularIntensityMap;
	#endif
#endif
#ifdef USE_CLEARCOAT
	uniform float clearcoat;
	uniform float clearcoatRoughness;
#endif
#ifdef USE_DISPERSION
	uniform float dispersion;
#endif
#ifdef USE_RETROREFLECTION
	uniform float retroreflectivity;
#endif
#ifdef USE_IRIDESCENCE
	uniform float iridescence;
	uniform float iridescenceIOR;
	uniform float iridescenceThicknessMinimum;
	uniform float iridescenceThicknessMaximum;
#endif
#ifdef USE_SHEEN
	uniform vec3 sheenColor;
	uniform float sheenRoughness;
	#ifdef USE_SHEEN_COLORMAP
		uniform sampler2D sheenColorMap;
	#endif
	#ifdef USE_SHEEN_ROUGHNESSMAP
		uniform sampler2D sheenRoughnessMap;
	#endif
#endif
#ifdef USE_ANISOTROPY
	uniform vec2 anisotropyVector;
	#ifdef USE_ANISOTROPYMAP
		uniform sampler2D anisotropyMap;
	#endif
#endif
varying vec3 vViewPosition;
#include <common>
#include <dithering_pars_fragment>
#include <color_pars_fragment>
#include <uv_pars_fragment>
#include <map_pars_fragment>
#include <alphamap_pars_fragment>
#include <alphatest_pars_fragment>
#include <alphahash_pars_fragment>
#include <aomap_pars_fragment>
#include <lightmap_pars_fragment>
#include <emissivemap_pars_fragment>
#include <iridescence_fragment>
#include <cube_uv_reflection_fragment>
#include <envmap_common_pars_fragment>
#include <envmap_physical_pars_fragment>
#include <fog_pars_fragment>
#include <lights_pars_begin>
#include <normal_pars_fragment>
#include <lights_physical_pars_fragment>
#include <transmission_pars_fragment>
#include <shadowmap_pars_fragment>
#include <bumpmap_pars_fragment>
#include <normalmap_pars_fragment>
#include <clearcoat_pars_fragment>
#include <iridescence_pars_fragment>
#include <roughnessmap_pars_fragment>
#include <metalnessmap_pars_fragment>
#include <logdepthbuf_pars_fragment>
#include <clipping_planes_pars_fragment>
void main() {
	vec4 diffuseColor = vec4( diffuse, opacity );
	#include <clipping_planes_fragment>
	ReflectedLight reflectedLight = ReflectedLight( vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ) );
	vec3 totalEmissiveRadiance = emissive;
	#include <logdepthbuf_fragment>
	#include <map_fragment>
	#include <color_fragment>
	#include <alphamap_fragment>
	#include <alphatest_fragment>
	#include <alphahash_fragment>
	#include <roughnessmap_fragment>
	#include <metalnessmap_fragment>
	#include <normal_fragment_begin>
	#include <normal_fragment_maps>
	#include <clearcoat_normal_fragment_begin>
	#include <clearcoat_normal_fragment_maps>
	#include <emissivemap_fragment>
	#include <lights_physical_fragment>
	#include <lights_fragment_begin>
	#include <lights_fragment_maps>
	#include <lights_fragment_end>
	#include <aomap_fragment>
	vec3 totalDiffuse = reflectedLight.directDiffuse + reflectedLight.indirectDiffuse;
	vec3 totalSpecular = reflectedLight.directSpecular + reflectedLight.indirectSpecular;
	#include <transmission_fragment>
	vec3 outgoingLight = totalDiffuse + totalSpecular + totalEmissiveRadiance;
	#ifdef USE_SHEEN
 
		outgoingLight = outgoingLight + sheenSpecularDirect + sheenSpecularIndirect;
 
 	#endif
	#ifdef USE_CLEARCOAT
		float dotNVcc = saturate( dot( geometryClearcoatNormal, geometryViewDir ) );
		vec3 Fcc = F_Schlick( material.clearcoatF0, material.clearcoatF90, dotNVcc );
		outgoingLight = outgoingLight * ( 1.0 - material.clearcoat * Fcc ) + ( clearcoatSpecularDirect + clearcoatSpecularIndirect ) * material.clearcoat;
	#endif
	#include <opaque_fragment>
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
	#include <fog_fragment>
	#include <premultiplied_alpha_fragment>
	#include <dithering_fragment>
}`,H_=`#define TOON
varying vec3 vViewPosition;
#include <common>
#include <batching_pars_vertex>
#include <uv_pars_vertex>
#include <displacementmap_pars_vertex>
#include <color_pars_vertex>
#include <fog_pars_vertex>
#include <normal_pars_vertex>
#include <morphtarget_pars_vertex>
#include <skinning_pars_vertex>
#include <shadowmap_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <clipping_planes_pars_vertex>
void main() {
	#include <uv_vertex>
	#include <color_vertex>
	#include <morphinstance_vertex>
	#include <morphcolor_vertex>
	#include <batching_vertex>
	#include <beginnormal_vertex>
	#include <morphnormal_vertex>
	#include <skinbase_vertex>
	#include <skinnormal_vertex>
	#include <defaultnormal_vertex>
	#include <normal_vertex>
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <skinning_vertex>
	#include <displacementmap_vertex>
	#include <project_vertex>
	#include <logdepthbuf_vertex>
	#include <clipping_planes_vertex>
	vViewPosition = - mvPosition.xyz;
	#include <worldpos_vertex>
	#include <shadowmap_vertex>
	#include <fog_vertex>
}`,V_=`#define TOON
uniform vec3 diffuse;
uniform vec3 emissive;
uniform float opacity;
#include <common>
#include <dithering_pars_fragment>
#include <color_pars_fragment>
#include <uv_pars_fragment>
#include <map_pars_fragment>
#include <alphamap_pars_fragment>
#include <alphatest_pars_fragment>
#include <alphahash_pars_fragment>
#include <aomap_pars_fragment>
#include <lightmap_pars_fragment>
#include <emissivemap_pars_fragment>
#include <gradientmap_pars_fragment>
#include <fog_pars_fragment>
#include <bsdfs>
#include <lights_pars_begin>
#include <normal_pars_fragment>
#include <lights_toon_pars_fragment>
#include <shadowmap_pars_fragment>
#include <bumpmap_pars_fragment>
#include <normalmap_pars_fragment>
#include <logdepthbuf_pars_fragment>
#include <clipping_planes_pars_fragment>
void main() {
	vec4 diffuseColor = vec4( diffuse, opacity );
	#include <clipping_planes_fragment>
	ReflectedLight reflectedLight = ReflectedLight( vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ) );
	vec3 totalEmissiveRadiance = emissive;
	#include <logdepthbuf_fragment>
	#include <map_fragment>
	#include <color_fragment>
	#include <alphamap_fragment>
	#include <alphatest_fragment>
	#include <alphahash_fragment>
	#include <normal_fragment_begin>
	#include <normal_fragment_maps>
	#include <emissivemap_fragment>
	#include <lights_toon_fragment>
	#include <lights_fragment_begin>
	#include <lights_fragment_maps>
	#include <lights_fragment_end>
	#include <aomap_fragment>
	vec3 outgoingLight = reflectedLight.directDiffuse + reflectedLight.indirectDiffuse + totalEmissiveRadiance;
	#include <opaque_fragment>
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
	#include <fog_fragment>
	#include <premultiplied_alpha_fragment>
	#include <dithering_fragment>
}`,G_=`uniform float size;
uniform float scale;
#include <common>
#include <color_pars_vertex>
#include <fog_pars_vertex>
#include <morphtarget_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <clipping_planes_pars_vertex>
#ifdef USE_POINTS_UV
	varying vec2 vUv;
	uniform mat3 uvTransform;
#endif
void main() {
	#ifdef USE_POINTS_UV
		vUv = ( uvTransform * vec3( uv, 1 ) ).xy;
	#endif
	#include <color_vertex>
	#include <morphinstance_vertex>
	#include <morphcolor_vertex>
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <project_vertex>
	gl_PointSize = size;
	#ifdef USE_SIZEATTENUATION
		bool isPerspective = isPerspectiveMatrix( projectionMatrix );
		if ( isPerspective ) gl_PointSize *= ( scale / - mvPosition.z );
	#endif
	#include <logdepthbuf_vertex>
	#include <clipping_planes_vertex>
	#include <worldpos_vertex>
	#include <fog_vertex>
}`,W_=`uniform vec3 diffuse;
uniform float opacity;
#include <common>
#include <color_pars_fragment>
#include <map_particle_pars_fragment>
#include <alphatest_pars_fragment>
#include <alphahash_pars_fragment>
#include <fog_pars_fragment>
#include <logdepthbuf_pars_fragment>
#include <clipping_planes_pars_fragment>
void main() {
	vec4 diffuseColor = vec4( diffuse, opacity );
	#include <clipping_planes_fragment>
	vec3 outgoingLight = vec3( 0.0 );
	#include <logdepthbuf_fragment>
	#include <map_particle_fragment>
	#include <color_fragment>
	#include <alphatest_fragment>
	#include <alphahash_fragment>
	outgoingLight = diffuseColor.rgb;
	#include <opaque_fragment>
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
	#include <fog_fragment>
	#include <premultiplied_alpha_fragment>
}`,X_=`#include <common>
#include <batching_pars_vertex>
#include <fog_pars_vertex>
#include <morphtarget_pars_vertex>
#include <skinning_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <shadowmap_pars_vertex>
void main() {
	#include <batching_vertex>
	#include <beginnormal_vertex>
	#include <morphinstance_vertex>
	#include <morphnormal_vertex>
	#include <skinbase_vertex>
	#include <skinnormal_vertex>
	#include <defaultnormal_vertex>
	#include <begin_vertex>
	#include <morphtarget_vertex>
	#include <skinning_vertex>
	#include <project_vertex>
	#include <logdepthbuf_vertex>
	#include <worldpos_vertex>
	#include <shadowmap_vertex>
	#include <fog_vertex>
}`,q_=`uniform vec3 color;
uniform float opacity;
#include <common>
#include <fog_pars_fragment>
#include <bsdfs>
#include <lights_pars_begin>
#include <logdepthbuf_pars_fragment>
#include <shadowmap_pars_fragment>
#include <shadowmask_pars_fragment>
void main() {
	#include <logdepthbuf_fragment>
	gl_FragColor = vec4( color, opacity * ( 1.0 - getShadowMask() ) );
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
	#include <fog_fragment>
	#include <premultiplied_alpha_fragment>
}`,Y_=`uniform float rotation;
uniform vec2 center;
#include <common>
#include <uv_pars_vertex>
#include <fog_pars_vertex>
#include <logdepthbuf_pars_vertex>
#include <clipping_planes_pars_vertex>
void main() {
	#include <uv_vertex>
	vec4 mvPosition = modelViewMatrix[ 3 ];
	vec2 scale = vec2( length( modelMatrix[ 0 ].xyz ), length( modelMatrix[ 1 ].xyz ) );
	#ifndef USE_SIZEATTENUATION
		bool isPerspective = isPerspectiveMatrix( projectionMatrix );
		if ( isPerspective ) scale *= - mvPosition.z;
	#endif
	vec2 alignedPosition = ( position.xy - ( center - vec2( 0.5 ) ) ) * scale;
	vec2 rotatedPosition;
	rotatedPosition.x = cos( rotation ) * alignedPosition.x - sin( rotation ) * alignedPosition.y;
	rotatedPosition.y = sin( rotation ) * alignedPosition.x + cos( rotation ) * alignedPosition.y;
	mvPosition.xy += rotatedPosition;
	gl_Position = projectionMatrix * mvPosition;
	#include <logdepthbuf_vertex>
	#include <clipping_planes_vertex>
	#include <fog_vertex>
}`,Z_=`uniform vec3 diffuse;
uniform float opacity;
#include <common>
#include <uv_pars_fragment>
#include <map_pars_fragment>
#include <alphamap_pars_fragment>
#include <alphatest_pars_fragment>
#include <alphahash_pars_fragment>
#include <fog_pars_fragment>
#include <logdepthbuf_pars_fragment>
#include <clipping_planes_pars_fragment>
void main() {
	vec4 diffuseColor = vec4( diffuse, opacity );
	#include <clipping_planes_fragment>
	vec3 outgoingLight = vec3( 0.0 );
	#include <logdepthbuf_fragment>
	#include <map_fragment>
	#include <alphamap_fragment>
	#include <alphatest_fragment>
	#include <alphahash_fragment>
	outgoingLight = diffuseColor.rgb;
	#include <opaque_fragment>
	#include <tonemapping_fragment>
	#include <colorspace_fragment>
	#include <fog_fragment>
}`,ae={alphahash_fragment:mm,alphahash_pars_fragment:gm,alphamap_fragment:_m,alphamap_pars_fragment:xm,alphatest_fragment:ym,alphatest_pars_fragment:vm,aomap_fragment:Mm,aomap_pars_fragment:Sm,batching_pars_vertex:bm,batching_vertex:Em,begin_vertex:Tm,beginnormal_vertex:wm,bsdfs:Am,iridescence_fragment:Rm,bumpmap_pars_fragment:Cm,clipping_planes_fragment:Pm,clipping_planes_pars_fragment:Im,clipping_planes_pars_vertex:Lm,clipping_planes_vertex:Dm,color_fragment:Um,color_pars_fragment:Nm,color_pars_vertex:Fm,color_vertex:Om,common:Bm,cube_uv_reflection_fragment:zm,defaultnormal_vertex:km,displacementmap_pars_vertex:Hm,displacementmap_vertex:Vm,emissivemap_fragment:Gm,emissivemap_pars_fragment:Wm,colorspace_fragment:Xm,colorspace_pars_fragment:qm,envmap_fragment:Ym,envmap_common_pars_fragment:Zm,envmap_pars_fragment:Jm,envmap_pars_vertex:$m,envmap_physical_pars_fragment:ag,envmap_vertex:Km,fog_vertex:jm,fog_pars_vertex:Qm,fog_fragment:tg,fog_pars_fragment:eg,gradientmap_pars_fragment:ng,lightmap_pars_fragment:ig,lights_lambert_fragment:sg,lights_lambert_pars_fragment:rg,lights_pars_begin:og,lights_toon_fragment:lg,lights_toon_pars_fragment:cg,lights_phong_fragment:hg,lights_phong_pars_fragment:ug,lights_physical_fragment:dg,lights_physical_pars_fragment:fg,lights_fragment_begin:pg,lights_fragment_maps:mg,lights_fragment_end:gg,lightprobes_pars_fragment:_g,logdepthbuf_fragment:xg,logdepthbuf_pars_fragment:yg,logdepthbuf_pars_vertex:vg,logdepthbuf_vertex:Mg,map_fragment:Sg,map_pars_fragment:bg,map_particle_fragment:Eg,map_particle_pars_fragment:Tg,metalnessmap_fragment:wg,metalnessmap_pars_fragment:Ag,morphinstance_vertex:Rg,morphcolor_vertex:Cg,morphnormal_vertex:Pg,morphtarget_pars_vertex:Ig,morphtarget_vertex:Lg,normal_fragment_begin:Dg,normal_fragment_maps:Ug,normal_pars_fragment:Ng,normal_pars_vertex:Fg,normal_vertex:Og,normalmap_pars_fragment:Bg,clearcoat_normal_fragment_begin:zg,clearcoat_normal_fragment_maps:kg,clearcoat_pars_fragment:Hg,iridescence_pars_fragment:Vg,opaque_fragment:Gg,packing:Wg,premultiplied_alpha_fragment:Xg,project_vertex:qg,dithering_fragment:Yg,dithering_pars_fragment:Zg,roughnessmap_fragment:Jg,roughnessmap_pars_fragment:$g,shadowmap_pars_fragment:Kg,shadowmap_pars_vertex:jg,shadowmap_vertex:Qg,shadowmask_pars_fragment:t_,skinbase_vertex:e_,skinning_pars_vertex:n_,skinning_vertex:i_,skinnormal_vertex:s_,specularmap_fragment:r_,specularmap_pars_fragment:o_,tonemapping_fragment:a_,tonemapping_pars_fragment:l_,transmission_fragment:c_,transmission_pars_fragment:h_,uv_pars_fragment:u_,uv_pars_vertex:d_,uv_vertex:f_,worldpos_vertex:p_,background_vert:m_,background_frag:g_,backgroundCube_vert:__,backgroundCube_frag:x_,cube_vert:y_,cube_frag:v_,depth_vert:M_,depth_frag:S_,distance_vert:b_,distance_frag:E_,equirect_vert:T_,equirect_frag:w_,linedashed_vert:A_,linedashed_frag:R_,meshbasic_vert:C_,meshbasic_frag:P_,meshlambert_vert:I_,meshlambert_frag:L_,meshmatcap_vert:D_,meshmatcap_frag:U_,meshnormal_vert:N_,meshnormal_frag:F_,meshphong_vert:O_,meshphong_frag:B_,meshphysical_vert:z_,meshphysical_frag:k_,meshtoon_vert:H_,meshtoon_frag:V_,points_vert:G_,points_frag:W_,shadow_vert:X_,shadow_frag:q_,sprite_vert:Y_,sprite_frag:Z_},Tt={common:{diffuse:{value:new Gt(16777215)},opacity:{value:1},map:{value:null},mapTransform:{value:new Qt},alphaMap:{value:null},alphaMapTransform:{value:new Qt},alphaTest:{value:0}},specularmap:{specularMap:{value:null},specularMapTransform:{value:new Qt}},envmap:{envMap:{value:null},envMapRotation:{value:new Qt},reflectivity:{value:1},ior:{value:1.5},refractionRatio:{value:.98},dfgLUT:{value:null}},aomap:{aoMap:{value:null},aoMapIntensity:{value:1},aoMapTransform:{value:new Qt}},lightmap:{lightMap:{value:null},lightMapIntensity:{value:1},lightMapTransform:{value:new Qt}},bumpmap:{bumpMap:{value:null},bumpMapTransform:{value:new Qt},bumpScale:{value:1}},normalmap:{normalMap:{value:null},normalMapTransform:{value:new Qt},normalScale:{value:new at(1,1)}},displacementmap:{displacementMap:{value:null},displacementMapTransform:{value:new Qt},displacementScale:{value:1},displacementBias:{value:0}},emissivemap:{emissiveMap:{value:null},emissiveMapTransform:{value:new Qt}},metalnessmap:{metalnessMap:{value:null},metalnessMapTransform:{value:new Qt}},roughnessmap:{roughnessMap:{value:null},roughnessMapTransform:{value:new Qt}},gradientmap:{gradientMap:{value:null}},fog:{fogDensity:{value:25e-5},fogNear:{value:1},fogFar:{value:2e3},fogColor:{value:new Gt(16777215)}},lights:{ambientLightColor:{value:[]},lightProbe:{value:[]},sunLights:{value:[],properties:{direction:{},color:{}}},sunLightShadows:{value:[],properties:{shadowIntensity:1,shadowBias:{},shadowNormalBias:{},shadowRadius:{},shadowMapSize:{}}},sunShadowMatrix:{value:[]},sunShadowCascade:{value:[]},directionalLights:{value:[],properties:{direction:{},color:{}}},directionalLightShadows:{value:[],properties:{shadowIntensity:1,shadowBias:{},shadowNormalBias:{},shadowRadius:{},shadowMapSize:{}}},directionalShadowMatrix:{value:[]},spotLights:{value:[],properties:{color:{},position:{},direction:{},distance:{},coneCos:{},penumbraCos:{},decay:{}}},spotLightShadows:{value:[],properties:{shadowIntensity:1,shadowBias:{},shadowNormalBias:{},shadowRadius:{},shadowMapSize:{}}},spotLightMap:{value:[]},spotLightMatrix:{value:[]},pointLights:{value:[],properties:{color:{},position:{},decay:{},distance:{}}},pointLightShadows:{value:[],properties:{shadowIntensity:1,shadowBias:{},shadowNormalBias:{},shadowRadius:{},shadowMapSize:{},shadowCameraNear:{},shadowCameraFar:{}}},pointShadowMatrix:{value:[]},hemisphereLights:{value:[],properties:{direction:{},skyColor:{},groundColor:{}}},rectAreaLights:{value:[],properties:{color:{},position:{},width:{},height:{}}},ltc_1:{value:null},ltc_2:{value:null},probesSH:{value:null},probesMin:{value:new D},probesMax:{value:new D},probesResolution:{value:new D}},points:{diffuse:{value:new Gt(16777215)},opacity:{value:1},size:{value:1},scale:{value:1},map:{value:null},alphaMap:{value:null},alphaMapTransform:{value:new Qt},alphaTest:{value:0},uvTransform:{value:new Qt}},sprite:{diffuse:{value:new Gt(16777215)},opacity:{value:1},center:{value:new at(.5,.5)},rotation:{value:0},map:{value:null},mapTransform:{value:new Qt},alphaMap:{value:null},alphaMapTransform:{value:new Qt},alphaTest:{value:0}}},Li={basic:{uniforms:bn([Tt.common,Tt.specularmap,Tt.envmap,Tt.aomap,Tt.lightmap,Tt.fog]),vertexShader:ae.meshbasic_vert,fragmentShader:ae.meshbasic_frag},lambert:{uniforms:bn([Tt.common,Tt.specularmap,Tt.envmap,Tt.aomap,Tt.lightmap,Tt.emissivemap,Tt.bumpmap,Tt.normalmap,Tt.displacementmap,Tt.fog,Tt.lights,{emissive:{value:new Gt(0)},envMapIntensity:{value:1}}]),vertexShader:ae.meshlambert_vert,fragmentShader:ae.meshlambert_frag},phong:{uniforms:bn([Tt.common,Tt.specularmap,Tt.envmap,Tt.aomap,Tt.lightmap,Tt.emissivemap,Tt.bumpmap,Tt.normalmap,Tt.displacementmap,Tt.fog,Tt.lights,{emissive:{value:new Gt(0)},specular:{value:new Gt(1118481)},shininess:{value:30},envMapIntensity:{value:1}}]),vertexShader:ae.meshphong_vert,fragmentShader:ae.meshphong_frag},standard:{uniforms:bn([Tt.common,Tt.envmap,Tt.aomap,Tt.lightmap,Tt.emissivemap,Tt.bumpmap,Tt.normalmap,Tt.displacementmap,Tt.roughnessmap,Tt.metalnessmap,Tt.fog,Tt.lights,{emissive:{value:new Gt(0)},roughness:{value:1},metalness:{value:0},envMapIntensity:{value:1}}]),vertexShader:ae.meshphysical_vert,fragmentShader:ae.meshphysical_frag},toon:{uniforms:bn([Tt.common,Tt.aomap,Tt.lightmap,Tt.emissivemap,Tt.bumpmap,Tt.normalmap,Tt.displacementmap,Tt.gradientmap,Tt.fog,Tt.lights,{emissive:{value:new Gt(0)}}]),vertexShader:ae.meshtoon_vert,fragmentShader:ae.meshtoon_frag},matcap:{uniforms:bn([Tt.common,Tt.bumpmap,Tt.normalmap,Tt.displacementmap,Tt.fog,{matcap:{value:null}}]),vertexShader:ae.meshmatcap_vert,fragmentShader:ae.meshmatcap_frag},points:{uniforms:bn([Tt.points,Tt.fog]),vertexShader:ae.points_vert,fragmentShader:ae.points_frag},dashed:{uniforms:bn([Tt.common,Tt.fog,{scale:{value:1},dashSize:{value:1},totalSize:{value:2}}]),vertexShader:ae.linedashed_vert,fragmentShader:ae.linedashed_frag},depth:{uniforms:bn([Tt.common,Tt.displacementmap]),vertexShader:ae.depth_vert,fragmentShader:ae.depth_frag},normal:{uniforms:bn([Tt.common,Tt.bumpmap,Tt.normalmap,Tt.displacementmap,{opacity:{value:1}}]),vertexShader:ae.meshnormal_vert,fragmentShader:ae.meshnormal_frag},sprite:{uniforms:bn([Tt.sprite,Tt.fog]),vertexShader:ae.sprite_vert,fragmentShader:ae.sprite_frag},background:{uniforms:{uvTransform:{value:new Qt},t2D:{value:null},backgroundIntensity:{value:1}},vertexShader:ae.background_vert,fragmentShader:ae.background_frag},backgroundCube:{uniforms:{envMap:{value:null},backgroundBlurriness:{value:0},backgroundIntensity:{value:1},backgroundRotation:{value:new Qt}},vertexShader:ae.backgroundCube_vert,fragmentShader:ae.backgroundCube_frag},cube:{uniforms:{tCube:{value:null},tFlip:{value:-1},opacity:{value:1}},vertexShader:ae.cube_vert,fragmentShader:ae.cube_frag},equirect:{uniforms:{tEquirect:{value:null}},vertexShader:ae.equirect_vert,fragmentShader:ae.equirect_frag},distance:{uniforms:bn([Tt.common,Tt.displacementmap,{referencePosition:{value:new D},nearDistance:{value:1},farDistance:{value:1e3}}]),vertexShader:ae.distance_vert,fragmentShader:ae.distance_frag},shadow:{uniforms:bn([Tt.lights,Tt.fog,{color:{value:new Gt(0)},opacity:{value:1}}]),vertexShader:ae.shadow_vert,fragmentShader:ae.shadow_frag}};Li.physical={uniforms:bn([Li.standard.uniforms,{clearcoat:{value:0},clearcoatMap:{value:null},clearcoatMapTransform:{value:new Qt},clearcoatNormalMap:{value:null},clearcoatNormalMapTransform:{value:new Qt},clearcoatNormalScale:{value:new at(1,1)},clearcoatRoughness:{value:0},clearcoatRoughnessMap:{value:null},clearcoatRoughnessMapTransform:{value:new Qt},dispersion:{value:0},retroreflectivity:{value:0},iridescence:{value:0},iridescenceMap:{value:null},iridescenceMapTransform:{value:new Qt},iridescenceIOR:{value:1.3},iridescenceThicknessMinimum:{value:100},iridescenceThicknessMaximum:{value:400},iridescenceThicknessMap:{value:null},iridescenceThicknessMapTransform:{value:new Qt},sheen:{value:0},sheenColor:{value:new Gt(0)},sheenColorMap:{value:null},sheenColorMapTransform:{value:new Qt},sheenRoughness:{value:1},sheenRoughnessMap:{value:null},sheenRoughnessMapTransform:{value:new Qt},transmission:{value:0},transmissionMap:{value:null},transmissionMapTransform:{value:new Qt},transmissionSamplerSize:{value:new at},transmissionSamplerMap:{value:null},thickness:{value:0},thicknessMap:{value:null},thicknessMapTransform:{value:new Qt},attenuationDistance:{value:0},attenuationColor:{value:new Gt(0)},specularColor:{value:new Gt(1,1,1)},specularColorMap:{value:null},specularColorMapTransform:{value:new Qt},specularIntensity:{value:1},specularIntensityMap:{value:null},specularIntensityMapTransform:{value:new Qt},anisotropyVector:{value:new at},anisotropyMap:{value:null},anisotropyMapTransform:{value:new Qt}}]),vertexShader:ae.meshphysical_vert,fragmentShader:ae.meshphysical_frag};var tc={r:0,b:0,g:0},J_=new pe,Ff=new Qt;Ff.set(-1,0,0,0,1,0,0,0,1);function $_(n,t,e,i,s,r){let o=new Gt(0),a=s===!0?0:1,l,c,h=null,u=0,d=null;function f(y){let b=y.isScene===!0?y.background:null;if(b&&b.isTexture){let x=y.backgroundBlurriness>0;b=t.get(b,x)}return b}function p(y){let b=!1,x=f(y);x===null?m(o,a):x&&x.isColor&&(m(x,1),b=!0);let S=n.xr.getEnvironmentBlendMode();S==="additive"?e.buffers.color.setClear(0,0,0,1,r):S==="alpha-blend"&&e.buffers.color.setClear(0,0,0,0,r),(n.autoClear||b)&&(e.buffers.depth.setTest(!0),e.buffers.depth.setMask(!0),e.buffers.color.setMask(!0),n.clear(n.autoClearColor,n.autoClearDepth,n.autoClearStencil))}function _(y,b){let x=f(b);x&&(x.isCubeTexture||x.mapping===Io)?(c===void 0&&(c=new Ht(new bi(1,1,1),new Dn({name:"BackgroundCubeMaterial",uniforms:ks(Li.backgroundCube.uniforms),vertexShader:Li.backgroundCube.vertexShader,fragmentShader:Li.backgroundCube.fragmentShader,side:Un,depthTest:!1,depthWrite:!1,fog:!1,allowOverride:!1})),c.geometry.deleteAttribute("normal"),c.geometry.deleteAttribute("uv"),c.onBeforeRender=function(S,E,C){this.matrixWorld.copyPosition(C.matrixWorld)},Object.defineProperty(c.material,"envMap",{get:function(){return this.uniforms.envMap.value}}),i.update(c)),c.material.uniforms.envMap.value=x,c.material.uniforms.backgroundBlurriness.value=b.backgroundBlurriness,c.material.uniforms.backgroundIntensity.value=b.backgroundIntensity,c.material.uniforms.backgroundRotation.value.setFromMatrix4(J_.makeRotationFromEuler(b.backgroundRotation)).transpose(),x.isCubeTexture&&x.isRenderTargetTexture===!1&&c.material.uniforms.backgroundRotation.value.premultiply(Ff),c.material.toneMapped=de.getTransfer(x.colorSpace)!==we,(h!==x||u!==x.version||d!==n.toneMapping)&&(c.material.needsUpdate=!0,h=x,u=x.version,d=n.toneMapping),c.layers.enableAll(),y.unshift(c,c.geometry,c.material,0,0,null)):x&&x.isTexture&&(l===void 0&&(l=new Ht(new hn(2,2),new Dn({name:"BackgroundMaterial",uniforms:ks(Li.background.uniforms),vertexShader:Li.background.vertexShader,fragmentShader:Li.background.fragmentShader,side:di,depthTest:!1,depthWrite:!1,fog:!1,allowOverride:!1})),l.geometry.deleteAttribute("normal"),Object.defineProperty(l.material,"map",{get:function(){return this.uniforms.t2D.value}}),i.update(l)),l.material.uniforms.t2D.value=x,l.material.uniforms.backgroundIntensity.value=b.backgroundIntensity,l.material.toneMapped=de.getTransfer(x.colorSpace)!==we,x.matrixAutoUpdate===!0&&x.updateMatrix(),l.material.uniforms.uvTransform.value.copy(x.matrix),(h!==x||u!==x.version||d!==n.toneMapping)&&(l.material.needsUpdate=!0,h=x,u=x.version,d=n.toneMapping),l.layers.enableAll(),y.unshift(l,l.geometry,l.material,0,0,null))}function m(y,b){y.getRGB(tc,Uh(n)),e.buffers.color.setClear(tc.r,tc.g,tc.b,b,r)}function g(){c!==void 0&&(c.geometry.dispose(),c.material.dispose(),c=void 0),l!==void 0&&(l.geometry.dispose(),l.material.dispose(),l=void 0)}return{getClearColor:function(){return o},setClearColor:function(y,b=1){o.set(y),a=b,m(o,a)},getClearAlpha:function(){return a},setClearAlpha:function(y){a=y,m(o,a)},render:p,addToRenderList:_,dispose:g}}function K_(n,t){let e=n.getParameter(n.MAX_VERTEX_ATTRIBS),i={},s=d(null),r=s,o=!1;function a(L,U,P,I,z){let H=!1,X=u(L,I,P,U);r!==X&&(r=X,c(r.object)),H=f(L,I,P,z),H&&p(L,I,P,z),z!==null&&t.update(z,n.ELEMENT_ARRAY_BUFFER),(H||o)&&(o=!1,x(L,U,P,I),z!==null&&n.bindBuffer(n.ELEMENT_ARRAY_BUFFER,t.get(z).buffer))}function l(){return n.createVertexArray()}function c(L){return n.bindVertexArray(L)}function h(L){return n.deleteVertexArray(L)}function u(L,U,P,I){let z=I.wireframe===!0,H=i[U.id];H===void 0&&(H={},i[U.id]=H);let X=L.isInstancedMesh===!0?L.id:0,rt=H[X];rt===void 0&&(rt={},H[X]=rt);let J=rt[P.id];J===void 0&&(J={},rt[P.id]=J);let tt=J[z];return tt===void 0&&(tt=d(l()),J[z]=tt),tt}function d(L){let U=[],P=[],I=[];for(let z=0;z<e;z++)U[z]=0,P[z]=0,I[z]=0;return{geometry:null,program:null,wireframe:!1,newAttributes:U,enabledAttributes:P,attributeDivisors:I,object:L,attributes:{},index:null}}function f(L,U,P,I){let z=r.attributes,H=U.attributes,X=0,rt=P.getAttributes();for(let J in rt)if(rt[J].location>=0){let et=z[J],Lt=H[J];if(Lt===void 0&&(J==="instanceMatrix"&&L.instanceMatrix&&(Lt=L.instanceMatrix),J==="instanceColor"&&L.instanceColor&&(Lt=L.instanceColor)),et===void 0||et.attribute!==Lt||Lt&&et.data!==Lt.data)return!0;X++}return r.attributesNum!==X||r.index!==I}function p(L,U,P,I){let z={},H=U.attributes,X=0,rt=P.getAttributes();for(let J in rt)if(rt[J].location>=0){let et=H[J];et===void 0&&(J==="instanceMatrix"&&L.instanceMatrix&&(et=L.instanceMatrix),J==="instanceColor"&&L.instanceColor&&(et=L.instanceColor));let Lt={};Lt.attribute=et,et&&et.data&&(Lt.data=et.data),z[J]=Lt,X++}r.attributes=z,r.attributesNum=X,r.index=I}function _(){let L=r.newAttributes;for(let U=0,P=L.length;U<P;U++)L[U]=0}function m(L){g(L,0)}function g(L,U){let P=r.newAttributes,I=r.enabledAttributes,z=r.attributeDivisors;P[L]=1,I[L]===0&&(n.enableVertexAttribArray(L),I[L]=1),z[L]!==U&&(n.vertexAttribDivisor(L,U),z[L]=U)}function y(){let L=r.newAttributes,U=r.enabledAttributes;for(let P=0,I=U.length;P<I;P++)U[P]!==L[P]&&(n.disableVertexAttribArray(P),U[P]=0)}function b(L,U,P,I,z,H,X){X===!0?n.vertexAttribIPointer(L,U,P,z,H):n.vertexAttribPointer(L,U,P,I,z,H)}function x(L,U,P,I){_();let z=I.attributes,H=P.getAttributes(),X=U.defaultAttributeValues;for(let rt in H){let J=H[rt];if(J.location>=0){let tt=z[rt];if(tt===void 0&&(rt==="instanceMatrix"&&L.instanceMatrix&&(tt=L.instanceMatrix),rt==="instanceColor"&&L.instanceColor&&(tt=L.instanceColor)),tt!==void 0){let et=tt.normalized,Lt=tt.itemSize,Ct=t.get(tt);if(Ct===void 0)continue;let se=Ct.buffer,ee=Ct.type,re=Ct.bytesPerElement,K=ee===n.INT||ee===n.UNSIGNED_INT||tt.gpuType===gl;if(tt.isInterleavedBufferAttribute){let nt=tt.data,bt=nt.stride,Xt=tt.offset;if(nt.isInstancedInterleavedBuffer){for(let St=0;St<J.locationSize;St++)g(J.location+St,nt.meshPerAttribute);L.isInstancedMesh!==!0&&I._maxInstanceCount===void 0&&(I._maxInstanceCount=nt.meshPerAttribute*nt.count)}else for(let St=0;St<J.locationSize;St++)m(J.location+St);n.bindBuffer(n.ARRAY_BUFFER,se);for(let St=0;St<J.locationSize;St++)b(J.location+St,Lt/J.locationSize,ee,et,bt*re,(Xt+Lt/J.locationSize*St)*re,K)}else{if(tt.isInstancedBufferAttribute){for(let nt=0;nt<J.locationSize;nt++)g(J.location+nt,tt.meshPerAttribute);L.isInstancedMesh!==!0&&I._maxInstanceCount===void 0&&(I._maxInstanceCount=tt.meshPerAttribute*tt.count)}else for(let nt=0;nt<J.locationSize;nt++)m(J.location+nt);n.bindBuffer(n.ARRAY_BUFFER,se);for(let nt=0;nt<J.locationSize;nt++)b(J.location+nt,Lt/J.locationSize,ee,et,Lt*re,Lt/J.locationSize*nt*re,K)}}else if(X!==void 0){let et=X[rt];if(et!==void 0)switch(et.length){case 2:n.vertexAttrib2fv(J.location,et);break;case 3:n.vertexAttrib3fv(J.location,et);break;case 4:n.vertexAttrib4fv(J.location,et);break;default:n.vertexAttrib1fv(J.location,et)}}}}y()}function S(){w();for(let L in i){let U=i[L];for(let P in U){let I=U[P];for(let z in I){let H=I[z];for(let X in H)h(H[X].object),delete H[X];delete I[z]}}delete i[L]}}function E(L){if(i[L.id]===void 0)return;let U=i[L.id];for(let P in U){let I=U[P];for(let z in I){let H=I[z];for(let X in H)h(H[X].object),delete H[X];delete I[z]}}delete i[L.id]}function C(L){for(let U in i){let P=i[U];for(let I in P){let z=P[I];if(z[L.id]===void 0)continue;let H=z[L.id];for(let X in H)h(H[X].object),delete H[X];delete z[L.id]}}}function v(L){for(let U in i){let P=i[U],I=L.isInstancedMesh===!0?L.id:0,z=P[I];if(z!==void 0){for(let H in z){let X=z[H];for(let rt in X)h(X[rt].object),delete X[rt];delete z[H]}delete P[I],Object.keys(P).length===0&&delete i[U]}}}function w(){A(),o=!0,r!==s&&(r=s,c(r.object))}function A(){s.geometry=null,s.program=null,s.wireframe=!1}return{setup:a,reset:w,resetDefaultState:A,dispose:S,releaseStatesOfGeometry:E,releaseStatesOfObject:v,releaseStatesOfProgram:C,initAttributes:_,enableAttribute:m,disableUnusedAttributes:y}}function j_(n,t,e){let i;function s(l){i=l}function r(l,c){n.drawArrays(i,l,c),e.update(c,i,1)}function o(l,c,h){h!==0&&(n.drawArraysInstanced(i,l,c,h),e.update(c,i,h))}function a(l,c,h){if(h===0)return;t.get("WEBGL_multi_draw").multiDrawArraysWEBGL(i,l,0,c,0,h);let d=0;for(let f=0;f<h;f++)d+=c[f];e.update(d,i,1)}this.setMode=s,this.render=r,this.renderInstances=o,this.renderMultiDraw=a}function Q_(n,t,e,i){let s;function r(){if(s!==void 0)return s;if(t.has("EXT_texture_filter_anisotropic")===!0){let C=t.get("EXT_texture_filter_anisotropic");s=n.getParameter(C.MAX_TEXTURE_MAX_ANISOTROPY_EXT)}else s=0;return s}function o(C){return!(C!==ei&&i.convert(C)!==n.getParameter(n.IMPLEMENTATION_COLOR_READ_FORMAT))}function a(C){let v=C===pi&&(t.has("EXT_color_buffer_half_float")||t.has("EXT_color_buffer_float"));return!(C!==zn&&C!==ti&&!v&&i.convert(C)!==n.getParameter(n.IMPLEMENTATION_COLOR_READ_TYPE))}function l(C){if(C==="highp"){if(n.getShaderPrecisionFormat(n.VERTEX_SHADER,n.HIGH_FLOAT).precision>0&&n.getShaderPrecisionFormat(n.FRAGMENT_SHADER,n.HIGH_FLOAT).precision>0)return"highp";C="mediump"}return C==="mediump"&&n.getShaderPrecisionFormat(n.VERTEX_SHADER,n.MEDIUM_FLOAT).precision>0&&n.getShaderPrecisionFormat(n.FRAGMENT_SHADER,n.MEDIUM_FLOAT).precision>0?"mediump":"lowp"}let c=e.precision!==void 0?e.precision:"highp",h=l(c);h!==c&&(Yt("WebGLRenderer:",c,"not supported, using",h,"instead."),c=h);let u=e.logarithmicDepthBuffer===!0,d=e.reversedDepthBuffer===!0&&t.has("EXT_clip_control");e.reversedDepthBuffer===!0&&d===!1&&Yt("WebGLRenderer: Unable to use reversed depth buffer due to missing EXT_clip_control extension. Fallback to default depth buffer.");let f=n.getParameter(n.MAX_TEXTURE_IMAGE_UNITS),p=n.getParameter(n.MAX_VERTEX_TEXTURE_IMAGE_UNITS),_=n.getParameter(n.MAX_TEXTURE_SIZE),m=n.getParameter(n.MAX_CUBE_MAP_TEXTURE_SIZE),g=n.getParameter(n.MAX_VERTEX_ATTRIBS),y=n.getParameter(n.MAX_VERTEX_UNIFORM_VECTORS),b=n.getParameter(n.MAX_VARYING_VECTORS),x=n.getParameter(n.MAX_FRAGMENT_UNIFORM_VECTORS),S=n.getParameter(n.MAX_SAMPLES),E=n.getParameter(n.SAMPLES);return{isWebGL2:!0,getMaxAnisotropy:r,getMaxPrecision:l,textureFormatReadable:o,textureTypeReadable:a,precision:c,logarithmicDepthBuffer:u,reversedDepthBuffer:d,maxTextures:f,maxVertexTextures:p,maxTextureSize:_,maxCubemapSize:m,maxAttributes:g,maxVertexUniforms:y,maxVaryings:b,maxFragmentUniforms:x,maxSamples:S,samples:E}}function t1(n){let t=this,e=null,i=0,s=!1,r=!1,o=new Wn,a=new Qt,l={value:null,needsUpdate:!1};this.uniform=l,this.numPlanes=0,this.numIntersection=0,this.init=function(u,d){let f=u.length!==0||d||i!==0||s;return s=d,i=u.length,f},this.beginShadows=function(){r=!0,h(null)},this.endShadows=function(){r=!1},this.setGlobalState=function(u,d){e=h(u,d,0)},this.setState=function(u,d,f){let p=u.clippingPlanes,_=u.clipIntersection,m=u.clipShadows,g=n.get(u);if(!s||p===null||p.length===0||r&&!m)r?h(null):c();else{let y=r?0:i,b=y*4,x=g.clippingState||null;l.value=x,x=h(p,d,b,f);for(let S=0;S!==b;++S)x[S]=e[S];g.clippingState=x,this.numIntersection=_?this.numPlanes:0,this.numPlanes+=y}};function c(){l.value!==e&&(l.value=e,l.needsUpdate=i>0),t.numPlanes=i,t.numIntersection=0}function h(u,d,f,p){let _=u!==null?u.length:0,m=null;if(_!==0){if(m=l.value,p!==!0||m===null){let g=f+_*4,y=d.matrixWorldInverse;a.getNormalMatrix(y),(m===null||m.length<g)&&(m=new Float32Array(g));for(let b=0,x=f;b!==_;++b,x+=4)o.copy(u[b]).applyMatrix4(y,a),o.normal.toArray(m,x),m[x+3]=o.constant}l.value=m,l.needsUpdate=!0}return t.numPlanes=_,t.numIntersection=0,m}}var Or=4,e1=6,n1=20,i1=256,Ho=new us,pf=new Gt,Bh=null,zh=0,kh=0,Hh=!1,s1=new D,Hs=new D,nc=class{constructor(t){this._renderer=t,this._pingPongRenderTarget=null,this._lodMax=0,this._cubeSize=0,this._sizeLods=[],this._lodMeshes=[],this._backgroundBox=null,this._cubemapMaterial=null,this._equirectMaterial=null,this._blurMaterial=null,this._ggxMaterial=null}fromScene(t,e=0,i=.1,s=100,r={}){let{size:o=256,position:a=s1}=r;Bh=this._renderer.getRenderTarget(),zh=this._renderer.getActiveCubeFace(),kh=this._renderer.getActiveMipmapLevel(),Hh=this._renderer.xr.enabled,this._renderer.xr.enabled=!1,this._setSize(o);let l=this._allocateTargets();return l.depthBuffer=!0,this._sceneToCubeUV(t,i,s,l,a),e>0&&this._blur(l,0,0,e),this._applyPMREM(l),this._cleanup(l),l}fromEquirectangular(t,e=null){return this._fromTexture(t,e)}fromCubemap(t,e=null){return this._fromTexture(t,e)}compileCubemapShader(){this._cubemapMaterial===null&&(this._cubemapMaterial=_f(),this._compileMaterial(this._cubemapMaterial))}compileEquirectangularShader(){this._equirectMaterial===null&&(this._equirectMaterial=gf(),this._compileMaterial(this._equirectMaterial))}dispose(){this._dispose(),this._cubemapMaterial!==null&&this._cubemapMaterial.dispose(),this._equirectMaterial!==null&&this._equirectMaterial.dispose(),this._backgroundBox!==null&&(this._backgroundBox.geometry.dispose(),this._backgroundBox.material.dispose())}_setSize(t){this._lodMax=Math.floor(Math.log2(t)),this._cubeSize=Math.pow(2,this._lodMax)}_dispose(){this._blurMaterial!==null&&this._blurMaterial.dispose(),this._ggxMaterial!==null&&this._ggxMaterial.dispose(),this._pingPongRenderTarget!==null&&this._pingPongRenderTarget.dispose();for(let t=0;t<this._lodMeshes.length;t++)this._lodMeshes[t].geometry.dispose()}_cleanup(t){this._renderer.setRenderTarget(Bh,zh,kh),this._renderer.xr.enabled=Hh,t.scissorTest=!1,Fr(t,0,0,t.width,t.height)}_fromTexture(t,e){t.mapping===gs||t.mapping===Bs?this._setSize(t.image.length===0?16:t.image[0].width||t.image[0].image.width):this._setSize(t.image.width/4),Bh=this._renderer.getRenderTarget(),zh=this._renderer.getActiveCubeFace(),kh=this._renderer.getActiveMipmapLevel(),Hh=this._renderer.xr.enabled,this._renderer.xr.enabled=!1;let i=e||this._allocateTargets();return this._textureToCubeUV(t,i),this._applyPMREM(i),this._cleanup(i),i}_allocateTargets(){let t=3*Math.max(this._cubeSize,112),e=4*this._cubeSize,i={magFilter:tn,minFilter:tn,generateMipmaps:!1,type:pi,format:ei,colorSpace:ro,depthBuffer:!1},s=mf(t,e,i);if(this._pingPongRenderTarget===null||this._pingPongRenderTarget.width!==t||this._pingPongRenderTarget.height!==e){this._pingPongRenderTarget!==null&&this._dispose(),this._pingPongRenderTarget=mf(t,e,i);let{_lodMax:r}=this;({lodMeshes:this._lodMeshes,sizeLods:this._sizeLods}=r1(r)),this._blurMaterial=a1(r,t,e),this._ggxMaterial=o1(r,t,e)}return s}_compileMaterial(t){let e=new Ht(new Pe,t);this._renderer.compile(e,Ho)}_sceneToCubeUV(t,e,i,s,r){let l=new an(90,1,e,i),c=[1,-1,1,1,1,1],h=[1,1,1,-1,-1,-1],u=this._renderer,d=u.autoClear,f=u.toneMapping;u.getClearColor(pf),u.toneMapping=Yn,u.autoClear=!1,u.state.buffers.depth.getReversed()&&(u.setRenderTarget(s),u.clearDepth(),u.setRenderTarget(null)),this._backgroundBox===null&&(this._backgroundBox=new Ht(new bi,new en({name:"PMREM.Background",side:Un,depthWrite:!1,depthTest:!1})));let _=this._backgroundBox,m=_.material,g=!1,y=t.background;y?y.isColor&&(m.color.copy(y),t.background=null,g=!0):(m.color.copy(pf),g=!0);for(let b=0;b<6;b++){let x=b%3;x===0?(l.up.set(0,c[b],0),l.position.set(r.x,r.y,r.z),l.lookAt(r.x+h[b],r.y,r.z)):x===1?(l.up.set(0,0,c[b]),l.position.set(r.x,r.y,r.z),l.lookAt(r.x,r.y+h[b],r.z)):(l.up.set(0,c[b],0),l.position.set(r.x,r.y,r.z),l.lookAt(r.x,r.y,r.z+h[b]));let S=this._cubeSize;Fr(s,x*S,b>2?S:0,S,S),u.setRenderTarget(s),g&&u.render(_,l),u.render(t,l)}u.toneMapping=f,u.autoClear=d,t.background=y}_textureToCubeUV(t,e){let i=this._renderer,s=t.mapping===gs||t.mapping===Bs;s?(this._cubemapMaterial===null&&(this._cubemapMaterial=_f()),this._cubemapMaterial.uniforms.flipEnvMap.value=t.isRenderTargetTexture===!1?-1:1):this._equirectMaterial===null&&(this._equirectMaterial=gf());let r=s?this._cubemapMaterial:this._equirectMaterial,o=this._lodMeshes[0];o.material=r;let a=r.uniforms;a.envMap.value=t;let l=this._cubeSize;Fr(e,0,0,3*l,2*l),i.setRenderTarget(e),i.render(o,Ho)}_applyPMREM(t){let e=this._renderer,i=e.autoClear;e.autoClear=!1;let s=this._lodMeshes.length;for(let r=1;r<s;r++)this._applyGGXFilter(t,r-1,r);e.autoClear=i}_applyGGXFilter(t,e,i){let s=this._renderer,r=this._pingPongRenderTarget,o=this._ggxMaterial,a=this._lodMeshes[i];a.material=o;let l=o.uniforms,c=i/(this._lodMeshes.length-1),h=e/(this._lodMeshes.length-1),u=Math.sqrt(c*c-h*h),d=c*1.25,f=u*d,{_lodMax:p}=this,_=this._sizeLods[i],m=3*_*(i>p-Or?i-p+Or:0),g=4*(this._cubeSize-_);l.envMap.value=t.texture,l.roughness.value=f,l.mipInt.value=p-e,Fr(r,m,g,3*_,2*_),s.setRenderTarget(r),s.render(a,Ho),l.envMap.value=r.texture,l.roughness.value=0,l.mipInt.value=p-i,Fr(t,m,g,3*_,2*_),s.setRenderTarget(t),s.render(a,Ho)}_blur(t,e,i,s){let r=this._pingPongRenderTarget,o=Math.min(s,Math.PI)/Math.SQRT2;this._blurPass(t,r,e,i,o),this._blurPass(r,t,i,i,o)}_blurPass(t,e,i,s,r){let o=this._renderer,a=this._blurMaterial,l=this._lodMeshes[s];l.material=a;let c=a.uniforms;c.envMap.value=t.texture,c.sigma.value=r,c.mipInt.value=this._lodMax-i;let h=this._sizeLods[s],u=3*h*(s>this._lodMax-Or?s-this._lodMax+Or:0),d=4*(this._cubeSize-h);Fr(e,u,d,3*h,2*h),o.setRenderTarget(e),o.render(l,Ho)}};function r1(n){let t=[],e=[],i=n,s=n-Or+1+e1;for(let r=0;r<s;r++){let o=Math.pow(2,i);t.push(o);let a=1/(o-2),l=-a,c=1+a,h=[l,l,c,l,c,c,l,l,c,c,l,c],u=6,d=6,f=3,p=new Float32Array(f*d*u),_=new Float32Array(f*d*u);for(let g=0;g<u;g++){let y=g%3*2/3-1,b=g>2?0:-1,x=[y,b,0,y+2/3,b,0,y+2/3,b+1,0,y,b,0,y+2/3,b+1,0,y,b+1,0];p.set(x,f*d*g);for(let S=0;S<d;S++){let E=h[S*2]*2-1,C=h[S*2+1]*2-1;g===0?Hs.set(1,C,E):g===1?Hs.set(-E,1,-C):g===2?Hs.set(-E,C,1):g===3?Hs.set(-1,C,-E):g===4?Hs.set(-E,-1,C):Hs.set(E,C,-1),Hs.toArray(_,(g*d+S)*f)}}let m=new Pe;m.setAttribute("position",new un(p,f)),m.setAttribute("outputDirection",new un(_,f)),e.push(new Ht(m,null)),i>Or&&i--}return{lodMeshes:e,sizeLods:t}}function mf(n,t,e){let i=new ln(n,t,e);return i.texture.mapping=Io,i.texture.name="PMREM.cubeUv",i.scissorTest=!0,i}function Fr(n,t,e,i,s){n.viewport.set(t,e,i,s),n.scissor.set(t,e,i,s)}function o1(n,t,e){return new Dn({name:"PMREMGGXConvolution",defines:{GGX_SAMPLES:i1,CUBEUV_TEXEL_WIDTH:1/t,CUBEUV_TEXEL_HEIGHT:1/e,CUBEUV_MAX_MIP:`${n}.0`},uniforms:{envMap:{value:null},roughness:{value:0},mipInt:{value:0}},vertexShader:rc(),fragmentShader:`

			precision highp float;
			precision highp int;

			varying vec3 vOutputDirection;

			uniform sampler2D envMap;
			uniform float roughness;
			uniform float mipInt;

			#define ENVMAP_TYPE_CUBE_UV
			#include <cube_uv_reflection_fragment>

			#define PI 3.14159265359

			// Van der Corput radical inverse
			float radicalInverse_VdC(uint bits) {
				bits = (bits << 16u) | (bits >> 16u);
				bits = ((bits & 0x55555555u) << 1u) | ((bits & 0xAAAAAAAAu) >> 1u);
				bits = ((bits & 0x33333333u) << 2u) | ((bits & 0xCCCCCCCCu) >> 2u);
				bits = ((bits & 0x0F0F0F0Fu) << 4u) | ((bits & 0xF0F0F0F0u) >> 4u);
				bits = ((bits & 0x00FF00FFu) << 8u) | ((bits & 0xFF00FF00u) >> 8u);
				return float(bits) * 2.3283064365386963e-10; // / 0x100000000
			}

			// Hammersley sequence
			vec2 hammersley(uint i, uint N) {
				return vec2(float(i) / float(N), radicalInverse_VdC(i));
			}

			// GGX VNDF importance sampling (Eric Heitz 2018)
			// "Sampling the GGX Distribution of Visible Normals"
			// https://jcgt.org/published/0007/04/01/
			vec3 importanceSampleGGX_VNDF(vec2 Xi, vec3 V, float roughness) {
				float alpha = roughness * roughness;

				// Section 4.1: Orthonormal basis
				vec3 T1 = vec3(1.0, 0.0, 0.0);
				vec3 T2 = cross(V, T1);

				// Section 4.2: Parameterization of projected area
				float r = sqrt(Xi.x);
				float phi = 2.0 * PI * Xi.y;
				float t1 = r * cos(phi);
				float t2 = r * sin(phi);
				float s = 0.5 * (1.0 + V.z);
				t2 = (1.0 - s) * sqrt(1.0 - t1 * t1) + s * t2;

				// Section 4.3: Reprojection onto hemisphere
				vec3 Nh = t1 * T1 + t2 * T2 + sqrt(max(0.0, 1.0 - t1 * t1 - t2 * t2)) * V;

				// Section 3.4: Transform back to ellipsoid configuration
				return normalize(vec3(alpha * Nh.x, alpha * Nh.y, max(0.0, Nh.z)));
			}

			void main() {
				vec3 N = normalize(vOutputDirection);
				vec3 V = N; // Assume view direction equals normal for pre-filtering

				vec3 prefilteredColor = vec3(0.0);
				float totalWeight = 0.0;

				// For very low roughness, just sample the environment directly
				if (roughness < 0.001) {
					gl_FragColor = vec4(bilinearCubeUV(envMap, N, mipInt), 1.0);
					return;
				}

				// Tangent space basis for VNDF sampling
				vec3 up = abs(N.z) < 0.999 ? vec3(0.0, 0.0, 1.0) : vec3(1.0, 0.0, 0.0);
				vec3 tangent = normalize(cross(up, N));
				vec3 bitangent = cross(N, tangent);

				for(uint i = 0u; i < uint(GGX_SAMPLES); i++) {
					vec2 Xi = hammersley(i, uint(GGX_SAMPLES));

					// For PMREM, V = N, so in tangent space V is always (0, 0, 1)
					vec3 H_tangent = importanceSampleGGX_VNDF(Xi, vec3(0.0, 0.0, 1.0), roughness);

					// Transform H back to world space
					vec3 H = normalize(tangent * H_tangent.x + bitangent * H_tangent.y + N * H_tangent.z);
					vec3 L = normalize(2.0 * dot(V, H) * H - V);

					float NdotL = max(dot(N, L), 0.0);

					if(NdotL > 0.0) {
						// Sample environment at fixed mip level
						// VNDF importance sampling handles the distribution filtering
						vec3 sampleColor = bilinearCubeUV(envMap, L, mipInt);

						// Weight by NdotL for the split-sum approximation
						// VNDF PDF naturally accounts for the visible microfacet distribution
						prefilteredColor += sampleColor * NdotL;
						totalWeight += NdotL;
					}
				}

				if (totalWeight > 0.0) {
					prefilteredColor = prefilteredColor / totalWeight;
				}

				gl_FragColor = vec4(prefilteredColor, 1.0);
			}
		`,blending:Ci,depthTest:!1,depthWrite:!1})}function a1(n,t,e){return new Dn({name:"SphericalGaussianBlur",defines:{SAMPLES:n1,CUBEUV_TEXEL_WIDTH:1/t,CUBEUV_TEXEL_HEIGHT:1/e,CUBEUV_MAX_MIP:`${n}.0`},uniforms:{envMap:{value:null},sigma:{value:0},mipInt:{value:0}},vertexShader:rc(),fragmentShader:`

			precision highp float;
			precision highp int;

			varying vec3 vOutputDirection;

			uniform sampler2D envMap;
			uniform float sigma;
			uniform float mipInt;

			#define ENVMAP_TYPE_CUBE_UV
			#include <cube_uv_reflection_fragment>

			#define PI 3.14159265359
			#define GOLDEN_ANGLE 2.39996322973

			void main() {

				if ( sigma == 0.0 ) {

					gl_FragColor = vec4( bilinearCubeUV( envMap, vOutputDirection, mipInt ), 1.0 );
					return;

				}

				vec3 outputDirection = normalize( vOutputDirection );

				vec3 up = abs( outputDirection.z ) < 0.999 ? vec3( 0.0, 0.0, 1.0 ) : vec3( 1.0, 0.0, 0.0 );
				vec3 tangent = normalize( cross( up, outputDirection ) );
				vec3 bitangent = cross( outputDirection, tangent );

				// Truncate the kernel at three standard deviations or at the antipode.
				float thetaMax = min( 3.0 * sigma, PI );
				float truncation = 1.0 - exp( - 0.5 * thetaMax * thetaMax / ( sigma * sigma ) );

				vec3 accumColor = vec3( 0.0 );
				float accumWeight = 0.0;

				for ( int i = 0; i < SAMPLES; i ++ ) {

					// Stratified inverse-CDF sampling of the Gaussian, placed on a golden-angle spiral.
					float stratum = ( float( i ) + 0.5 ) / float( SAMPLES );
					float theta = sigma * sqrt( - 2.0 * log( 1.0 - stratum * truncation ) );
					float phi = float( i ) * GOLDEN_ANGLE;

					vec3 offset = cos( phi ) * tangent + sin( phi ) * bitangent;
					vec3 sampleDirection = cos( theta ) * outputDirection + sin( theta ) * offset;

					// Correct the planar sample density to solid angle.
					float weight = sin( theta ) / theta;

					accumColor += weight * bilinearCubeUV( envMap, sampleDirection, mipInt );
					accumWeight += weight;

				}

				gl_FragColor = vec4( accumColor / accumWeight, 1.0 );

			}
		`,blending:Ci,depthTest:!1,depthWrite:!1})}function gf(){return new Dn({name:"EquirectangularToCubeUV",uniforms:{envMap:{value:null}},vertexShader:rc(),fragmentShader:`

			precision mediump float;
			precision mediump int;

			varying vec3 vOutputDirection;

			uniform sampler2D envMap;

			#include <common>

			void main() {

				vec3 outputDirection = normalize( vOutputDirection );
				vec2 uv = equirectUv( outputDirection );

				gl_FragColor = vec4( texture2D ( envMap, uv ).rgb, 1.0 );

			}
		`,blending:Ci,depthTest:!1,depthWrite:!1})}function _f(){return new Dn({name:"CubemapToCubeUV",uniforms:{envMap:{value:null},flipEnvMap:{value:-1}},vertexShader:rc(),fragmentShader:`

			precision mediump float;
			precision mediump int;

			uniform float flipEnvMap;

			varying vec3 vOutputDirection;

			uniform samplerCube envMap;

			void main() {

				gl_FragColor = textureCube( envMap, vec3( flipEnvMap * vOutputDirection.x, vOutputDirection.yz ) );

			}
		`,blending:Ci,depthTest:!1,depthWrite:!1})}function rc(){return`

		precision mediump float;
		precision mediump int;

		attribute vec3 outputDirection;

		varying vec3 vOutputDirection;

		void main() {

			vOutputDirection = outputDirection;
			gl_Position = vec4( position, 1.0 );

		}
	`}var ic=class extends ln{constructor(t=1,e={}){super(t,t,e),this.isWebGLCubeRenderTarget=!0;let i={width:t,height:t,depth:1},s=[i,i,i,i,i,i];this.texture=new fo(s),this._setTextureOptions(e),this.texture.isRenderTargetTexture=!0}fromEquirectangularTexture(t,e){this.texture.type=e.type,this.texture.colorSpace=e.colorSpace,this.texture.generateMipmaps=e.generateMipmaps,this.texture.minFilter=e.minFilter,this.texture.magFilter=e.magFilter;let i={uniforms:{tEquirect:{value:null}},vertexShader:`

				varying vec3 vWorldDirection;

				vec3 transformDirection( in vec3 dir, in mat4 matrix ) {

					return normalize( ( matrix * vec4( dir, 0.0 ) ).xyz );

				}

				void main() {

					vWorldDirection = transformDirection( position, modelMatrix );

					#include <begin_vertex>
					#include <project_vertex>

				}
			`,fragmentShader:`

				uniform sampler2D tEquirect;

				varying vec3 vWorldDirection;

				#include <common>

				void main() {

					vec3 direction = normalize( vWorldDirection );

					vec2 sampleUV = equirectUv( direction );

					gl_FragColor = texture2D( tEquirect, sampleUV );

				}
			`},s=new bi(5,5,5),r=new Dn({name:"CubemapFromEquirect",uniforms:ks(i.uniforms),vertexShader:i.vertexShader,fragmentShader:i.fragmentShader,side:Un,blending:Ci});r.uniforms.tEquirect.value=e;let o=new Ht(s,r),a=e.minFilter;return e.minFilter===Pi&&(e.minFilter=tn),new ul(1,10,this).update(t,o),e.minFilter=a,o.geometry.dispose(),o.material.dispose(),this}clear(t,e=!0,i=!0,s=!0){let r=t.getRenderTarget();for(let o=0;o<6;o++)t.setRenderTarget(this,o),t.clear(e,i,s);t.setRenderTarget(r)}};function l1(n){let t=new WeakMap,e=new WeakMap,i=null;function s(d,f=!1){return d==null?null:f?o(d):r(d)}function r(d){if(d&&d.isTexture){let f=d.mapping;if(f===fl||f===pl)if(t.has(d)){let p=t.get(d).texture;return a(p,d.mapping)}else{let p=d.image;if(p&&p.height>0){let _=new ic(p.height);return _.fromEquirectangularTexture(n,d),t.set(d,_),d.addEventListener("dispose",c),a(_.texture,d.mapping)}else return null}}return d}function o(d){if(d&&d.isTexture){let f=d.mapping,p=f===fl||f===pl,_=f===gs||f===Bs;if(p||_){let m=e.get(d),g=m!==void 0?m.texture.pmremVersion:0;if(d.isRenderTargetTexture&&d.pmremVersion!==g)return i===null&&(i=new nc(n)),m=p?i.fromEquirectangular(d,m):i.fromCubemap(d,m),m.texture.pmremVersion=d.pmremVersion,e.set(d,m),m.texture;if(m!==void 0)return m.texture;{let y=d.image;return p&&y&&y.height>0||_&&y&&l(y)?(i===null&&(i=new nc(n)),m=p?i.fromEquirectangular(d):i.fromCubemap(d),m.texture.pmremVersion=d.pmremVersion,e.set(d,m),d.addEventListener("dispose",h),m.texture):null}}}return d}function a(d,f){return f===fl?d.mapping=gs:f===pl&&(d.mapping=Bs),d}function l(d){let f=0,p=6;for(let _=0;_<p;_++)d[_]!==void 0&&f++;return f===p}function c(d){let f=d.target;f.removeEventListener("dispose",c);let p=t.get(f);p!==void 0&&(t.delete(f),p.dispose())}function h(d){let f=d.target;f.removeEventListener("dispose",h);let p=e.get(f);p!==void 0&&(e.delete(f),p.dispose())}function u(){t=new WeakMap,e=new WeakMap,i!==null&&(i.dispose(),i=null)}return{get:s,dispose:u}}function c1(n){let t={};function e(i){if(t[i]!==void 0)return t[i];let s=n.getExtension(i);return t[i]=s,s}return{has:function(i){return e(i)!==null},init:function(){e("EXT_color_buffer_float"),e("WEBGL_clip_cull_distance"),e("OES_texture_float_linear"),e("EXT_color_buffer_half_float"),e("WEBGL_multisampled_render_to_texture"),e("WEBGL_render_shared_exponent")},get:function(i){let s=e(i);return s===null&&Ps("WebGLRenderer: "+i+" extension not supported."),s}}}function h1(n,t,e,i){let s={},r=new WeakMap;function o(u){let d=u.target;d.index!==null&&t.remove(d.index);for(let p in d.attributes)t.remove(d.attributes[p]);d.removeEventListener("dispose",o),delete s[d.id];let f=r.get(d);f&&(t.remove(f),r.delete(d)),i.releaseStatesOfGeometry(d),d.isInstancedBufferGeometry===!0&&delete d._maxInstanceCount,e.memory.geometries--}function a(u,d){return s[d.id]===!0||(d.addEventListener("dispose",o),s[d.id]=!0,e.memory.geometries++),d}function l(u){let d=u.attributes;for(let f in d)t.update(d[f],n.ARRAY_BUFFER)}function c(u){let d=[],f=u.index,p=u.attributes.position,_=0;if(p===void 0)return;if(f!==null){let y=f.array;_=f.version;for(let b=0,x=y.length;b<x;b+=3){let S=y[b+0],E=y[b+1],C=y[b+2];d.push(S,E,E,C,C,S)}}else{let y=p.array;_=p.version;for(let b=0,x=y.length/3-1;b<x;b+=3){let S=b+0,E=b+1,C=b+2;d.push(S,E,E,C,C,S)}}let m=new(p.count>=65535?ho:co)(d,1);m.version=_;let g=r.get(u);g&&t.remove(g),r.set(u,m)}function h(u){let d=r.get(u);if(d){let f=u.index;f!==null&&d.version<f.version&&c(u)}else c(u);return r.get(u)}return{get:a,update:l,getWireframeAttribute:h}}function u1(n,t,e){let i;function s(u){i=u}let r,o;function a(u){r=u.type,o=u.bytesPerElement}function l(u,d){n.drawElements(i,d,r,u*o),e.update(d,i,1)}function c(u,d,f){f!==0&&(n.drawElementsInstanced(i,d,r,u*o,f),e.update(d,i,f))}function h(u,d,f){if(f===0)return;t.get("WEBGL_multi_draw").multiDrawElementsWEBGL(i,d,0,r,u,0,f);let _=0;for(let m=0;m<f;m++)_+=d[m];e.update(_,i,1)}this.setMode=s,this.setIndex=a,this.render=l,this.renderInstances=c,this.renderMultiDraw=h}function d1(n){let t={geometries:0,textures:0},e={frame:0,calls:0,triangles:0,points:0,lines:0};function i(r,o,a){switch(e.calls++,o){case n.TRIANGLES:e.triangles+=a*(r/3);break;case n.LINES:e.lines+=a*(r/2);break;case n.LINE_STRIP:e.lines+=a*(r-1);break;case n.LINE_LOOP:e.lines+=a*r;break;case n.POINTS:e.points+=a*r;break;default:Jt("WebGLInfo: Unknown draw mode:",o);break}}function s(){e.calls=0,e.triangles=0,e.points=0,e.lines=0}return{memory:t,render:e,programs:null,autoReset:!0,reset:s,update:i}}function f1(n,t,e){let i=new WeakMap,s=new Be;function r(o,a,l){let c=o.morphTargetInfluences,h=a.morphAttributes.position||a.morphAttributes.normal||a.morphAttributes.color,u=h!==void 0?h.length:0,d=i.get(a);if(d===void 0||d.count!==u){let w=function(){C.dispose(),i.delete(a),a.removeEventListener("dispose",w)};d!==void 0&&d.texture.dispose();let f=a.morphAttributes.position!==void 0,p=a.morphAttributes.normal!==void 0,_=a.morphAttributes.color!==void 0,m=a.morphAttributes.position||[],g=a.morphAttributes.normal||[],y=a.morphAttributes.color||[],b=0;f===!0&&(b=1),p===!0&&(b=2),_===!0&&(b=3);let x=a.attributes.position.count*b,S=1;x>t.maxTextureSize&&(S=Math.ceil(x/t.maxTextureSize),x=t.maxTextureSize);let E=new Float32Array(x*S*4*u),C=new ao(E,x,S,u);C.type=ti,C.needsUpdate=!0;let v=b*4;for(let A=0;A<u;A++){let L=m[A],U=g[A],P=y[A],I=x*S*4*A;for(let z=0;z<L.count;z++){let H=z*v;f===!0&&(s.fromBufferAttribute(L,z),E[I+H+0]=s.x,E[I+H+1]=s.y,E[I+H+2]=s.z,E[I+H+3]=0),p===!0&&(s.fromBufferAttribute(U,z),E[I+H+4]=s.x,E[I+H+5]=s.y,E[I+H+6]=s.z,E[I+H+7]=0),_===!0&&(s.fromBufferAttribute(P,z),E[I+H+8]=s.x,E[I+H+9]=s.y,E[I+H+10]=s.z,E[I+H+11]=P.itemSize===4?s.w:1)}}d={count:u,texture:C,size:new at(x,S)},i.set(a,d),a.addEventListener("dispose",w)}if(o.isInstancedMesh===!0&&o.morphTexture!==null)l.getUniforms().setValue(n,"morphTexture",o.morphTexture,e);else{let f=0;for(let _=0;_<c.length;_++)f+=c[_];let p=a.morphTargetsRelative?1:1-f;l.getUniforms().setValue(n,"morphTargetBaseInfluence",p),l.getUniforms().setValue(n,"morphTargetInfluences",c)}l.getUniforms().setValue(n,"morphTargetsTexture",d.texture,e),l.getUniforms().setValue(n,"morphTargetsTextureSize",d.size)}return{update:r}}function p1(n,t,e,i,s){let r=new WeakMap;function o(c){let h=s.render.frame,u=c.geometry,d=t.get(c,u);if(r.get(d)!==h&&(t.update(d),r.set(d,h)),c.isInstancedMesh&&(c.hasEventListener("dispose",l)===!1&&c.addEventListener("dispose",l),r.get(c)!==h&&(e.update(c.instanceMatrix,n.ARRAY_BUFFER),c.instanceColor!==null&&e.update(c.instanceColor,n.ARRAY_BUFFER),r.set(c,h))),c.isSkinnedMesh){let f=c.skeleton;r.get(f)!==h&&(f.update(),r.set(f,h))}return d}function a(){r=new WeakMap}function l(c){let h=c.target;h.removeEventListener("dispose",l),i.releaseStatesOfObject(h),e.remove(h.instanceMatrix),h.instanceColor!==null&&e.remove(h.instanceColor)}return{update:o,dispose:a}}var m1={[gh]:"LINEAR_TONE_MAPPING",[_h]:"REINHARD_TONE_MAPPING",[xh]:"CINEON_TONE_MAPPING",[yh]:"ACES_FILMIC_TONE_MAPPING",[Mh]:"AGX_TONE_MAPPING",[Sh]:"NEUTRAL_TONE_MAPPING",[vh]:"CUSTOM_TONE_MAPPING"};function g1(n,t,e,i,s,r){let o=new ln(t,e,{type:n,depthBuffer:s,stencilBuffer:r,samples:i?4:0,storeMultisampledDepthBuffer:!1,storeMultisampledStencilBuffer:!1,resolveDepthBuffer:!1,resolveStencilBuffer:!1}),a=null,l=null,c=new Pe;c.setAttribute("position",new Kt([-1,3,0,-1,-1,0,3,-1,0],3)),c.setAttribute("uv",new Kt([0,2,0,0,2,0],2));let h=new Ka({uniforms:{tDiffuse:{value:null}},vertexShader:`
			precision highp float;

			uniform mat4 modelViewMatrix;
			uniform mat4 projectionMatrix;

			attribute vec3 position;
			attribute vec2 uv;

			varying vec2 vUv;

			void main() {
				vUv = uv;
				gl_Position = projectionMatrix * modelViewMatrix * vec4( position, 1.0 );
			}`,fragmentShader:`
			precision highp float;

			uniform sampler2D tDiffuse;

			varying vec2 vUv;

			#include <tonemapping_pars_fragment>
			#include <colorspace_pars_fragment>

			void main() {
				gl_FragColor = texture2D( tDiffuse, vUv );

				#ifdef LINEAR_TONE_MAPPING
					gl_FragColor.rgb = LinearToneMapping( gl_FragColor.rgb );
				#elif defined( REINHARD_TONE_MAPPING )
					gl_FragColor.rgb = ReinhardToneMapping( gl_FragColor.rgb );
				#elif defined( CINEON_TONE_MAPPING )
					gl_FragColor.rgb = CineonToneMapping( gl_FragColor.rgb );
				#elif defined( ACES_FILMIC_TONE_MAPPING )
					gl_FragColor.rgb = ACESFilmicToneMapping( gl_FragColor.rgb );
				#elif defined( AGX_TONE_MAPPING )
					gl_FragColor.rgb = AgXToneMapping( gl_FragColor.rgb );
				#elif defined( NEUTRAL_TONE_MAPPING )
					gl_FragColor.rgb = NeutralToneMapping( gl_FragColor.rgb );
				#elif defined( CUSTOM_TONE_MAPPING )
					gl_FragColor.rgb = CustomToneMapping( gl_FragColor.rgb );
				#endif

				#ifdef SRGB_TRANSFER
					gl_FragColor = sRGBTransferOETF( gl_FragColor );
				#endif
			}`,depthTest:!1,depthWrite:!1}),u=new Ht(c,h),d=new us(-1,1,1,-1,0,1),f=null,p=null,_=!1,m,g=null,y=[],b=!1;this.setSize=function(x,S){o.setSize(x,S),a!==null&&a.setSize(x,S),l!==null&&l.setSize(x,S);for(let E=0;E<y.length;E++){let C=y[E];C.setSize&&C.setSize(x,S)}},this.setEffects=function(x){y=x,b=y.length>0&&y[0].isRenderPass===!0;let S=o.width,E=o.height;y.length>0&&a===null&&(a=new ln(S,E,{type:pi,depthBuffer:!1,stencilBuffer:!1}),l=new ln(S,E,{type:pi,depthBuffer:!1,stencilBuffer:!1}));for(let C=0;C<y.length;C++){let v=y[C];v.setSize&&v.setSize(S,E)}},this.begin=function(x,S){if(_||x.toneMapping===Yn&&y.length===0)return!1;if(g=S,S!==null){let E=S.width,C=S.height;(o.width!==E||o.height!==C)&&this.setSize(E,C)}return b===!1&&x.setRenderTarget(o),m=x.toneMapping,x.toneMapping=Yn,!0},this.hasRenderPass=function(){return b},this.end=function(x,S){x.toneMapping=m,_=!0;let E=o,C=a;for(let v=0;v<y.length;v++){let w=y[v];w.enabled!==!1&&(w.render(x,C,E,S),w.needsSwap!==!1&&(E=C,C=C===a?l:a))}if(f!==x.outputColorSpace||p!==x.toneMapping){f=x.outputColorSpace,p=x.toneMapping,h.defines={},de.getTransfer(f)===we&&(h.defines.SRGB_TRANSFER="");let v=m1[p];v&&(h.defines[v]=""),h.needsUpdate=!0}h.uniforms.tDiffuse.value=E.texture,x.setRenderTarget(g),x.render(u,d),g=null,_=!1},this.isCompositing=function(){return _},this.dispose=function(){o.dispose(),a!==null&&a.dispose(),l!==null&&l.dispose(),c.dispose(),h.dispose()}}var Of=new Sn,Wh=new Si(1,1),Bf=new ao,zf=new Ga,kf=new fo,xf=[],yf=[],vf=new Float32Array(16),Mf=new Float32Array(9),Sf=new Float32Array(4);function zr(n,t,e){let i=n[0];if(i<=0||i>0)return n;let s=t*e,r=xf[s];if(r===void 0&&(r=new Float32Array(s),xf[s]=r),t!==0){i.toArray(r,0);for(let o=1,a=0;o!==t;++o)a+=e,n[o].toArray(r,a)}return r}function nn(n,t){if(n.length!==t.length)return!1;for(let e=0,i=n.length;e<i;e++)if(n[e]!==t[e])return!1;return!0}function sn(n,t){for(let e=0,i=t.length;e<i;e++)n[e]=t[e]}function oc(n,t){let e=yf[t];e===void 0&&(e=new Int32Array(t),yf[t]=e);for(let i=0;i!==t;++i)e[i]=n.allocateTextureUnit();return e}function _1(n,t){let e=this.cache;e[0]!==t&&(n.uniform1f(this.addr,t),e[0]=t)}function x1(n,t){let e=this.cache;if(t.x!==void 0)(e[0]!==t.x||e[1]!==t.y)&&(n.uniform2f(this.addr,t.x,t.y),e[0]=t.x,e[1]=t.y);else{if(nn(e,t))return;n.uniform2fv(this.addr,t),sn(e,t)}}function y1(n,t){let e=this.cache;if(t.x!==void 0)(e[0]!==t.x||e[1]!==t.y||e[2]!==t.z)&&(n.uniform3f(this.addr,t.x,t.y,t.z),e[0]=t.x,e[1]=t.y,e[2]=t.z);else if(t.r!==void 0)(e[0]!==t.r||e[1]!==t.g||e[2]!==t.b)&&(n.uniform3f(this.addr,t.r,t.g,t.b),e[0]=t.r,e[1]=t.g,e[2]=t.b);else{if(nn(e,t))return;n.uniform3fv(this.addr,t),sn(e,t)}}function v1(n,t){let e=this.cache;if(t.x!==void 0)(e[0]!==t.x||e[1]!==t.y||e[2]!==t.z||e[3]!==t.w)&&(n.uniform4f(this.addr,t.x,t.y,t.z,t.w),e[0]=t.x,e[1]=t.y,e[2]=t.z,e[3]=t.w);else{if(nn(e,t))return;n.uniform4fv(this.addr,t),sn(e,t)}}function M1(n,t){let e=this.cache,i=t.elements;if(i===void 0){if(nn(e,t))return;n.uniformMatrix2fv(this.addr,!1,t),sn(e,t)}else{if(nn(e,i))return;Sf.set(i),n.uniformMatrix2fv(this.addr,!1,Sf),sn(e,i)}}function S1(n,t){let e=this.cache,i=t.elements;if(i===void 0){if(nn(e,t))return;n.uniformMatrix3fv(this.addr,!1,t),sn(e,t)}else{if(nn(e,i))return;Mf.set(i),n.uniformMatrix3fv(this.addr,!1,Mf),sn(e,i)}}function b1(n,t){let e=this.cache,i=t.elements;if(i===void 0){if(nn(e,t))return;n.uniformMatrix4fv(this.addr,!1,t),sn(e,t)}else{if(nn(e,i))return;vf.set(i),n.uniformMatrix4fv(this.addr,!1,vf),sn(e,i)}}function E1(n,t){let e=this.cache;e[0]!==t&&(n.uniform1i(this.addr,t),e[0]=t)}function T1(n,t){let e=this.cache;if(t.x!==void 0)(e[0]!==t.x||e[1]!==t.y)&&(n.uniform2i(this.addr,t.x,t.y),e[0]=t.x,e[1]=t.y);else{if(nn(e,t))return;n.uniform2iv(this.addr,t),sn(e,t)}}function w1(n,t){let e=this.cache;if(t.x!==void 0)(e[0]!==t.x||e[1]!==t.y||e[2]!==t.z)&&(n.uniform3i(this.addr,t.x,t.y,t.z),e[0]=t.x,e[1]=t.y,e[2]=t.z);else{if(nn(e,t))return;n.uniform3iv(this.addr,t),sn(e,t)}}function A1(n,t){let e=this.cache;if(t.x!==void 0)(e[0]!==t.x||e[1]!==t.y||e[2]!==t.z||e[3]!==t.w)&&(n.uniform4i(this.addr,t.x,t.y,t.z,t.w),e[0]=t.x,e[1]=t.y,e[2]=t.z,e[3]=t.w);else{if(nn(e,t))return;n.uniform4iv(this.addr,t),sn(e,t)}}function R1(n,t){let e=this.cache;e[0]!==t&&(n.uniform1ui(this.addr,t),e[0]=t)}function C1(n,t){let e=this.cache;if(t.x!==void 0)(e[0]!==t.x||e[1]!==t.y)&&(n.uniform2ui(this.addr,t.x,t.y),e[0]=t.x,e[1]=t.y);else{if(nn(e,t))return;n.uniform2uiv(this.addr,t),sn(e,t)}}function P1(n,t){let e=this.cache;if(t.x!==void 0)(e[0]!==t.x||e[1]!==t.y||e[2]!==t.z)&&(n.uniform3ui(this.addr,t.x,t.y,t.z),e[0]=t.x,e[1]=t.y,e[2]=t.z);else{if(nn(e,t))return;n.uniform3uiv(this.addr,t),sn(e,t)}}function I1(n,t){let e=this.cache;if(t.x!==void 0)(e[0]!==t.x||e[1]!==t.y||e[2]!==t.z||e[3]!==t.w)&&(n.uniform4ui(this.addr,t.x,t.y,t.z,t.w),e[0]=t.x,e[1]=t.y,e[2]=t.z,e[3]=t.w);else{if(nn(e,t))return;n.uniform4uiv(this.addr,t),sn(e,t)}}function L1(n,t,e){let i=this.cache,s=e.allocateTextureUnit();i[0]!==s&&(n.uniform1i(this.addr,s),i[0]=s);let r;this.type===n.SAMPLER_2D_SHADOW?(Wh.compareFunction=e.isReversedDepthBuffer()?Ql:jl,r=Wh):r=Of,e.setTexture2D(t||r,s)}function D1(n,t,e){let i=this.cache,s=e.allocateTextureUnit();i[0]!==s&&(n.uniform1i(this.addr,s),i[0]=s),e.setTexture3D(t||zf,s)}function U1(n,t,e){let i=this.cache,s=e.allocateTextureUnit();i[0]!==s&&(n.uniform1i(this.addr,s),i[0]=s),e.setTextureCube(t||kf,s)}function N1(n,t,e){let i=this.cache,s=e.allocateTextureUnit();i[0]!==s&&(n.uniform1i(this.addr,s),i[0]=s),e.setTexture2DArray(t||Bf,s)}function F1(n){switch(n){case 5126:return _1;case 35664:return x1;case 35665:return y1;case 35666:return v1;case 35674:return M1;case 35675:return S1;case 35676:return b1;case 5124:case 35670:return E1;case 35667:case 35671:return T1;case 35668:case 35672:return w1;case 35669:case 35673:return A1;case 5125:return R1;case 36294:return C1;case 36295:return P1;case 36296:return I1;case 35678:case 36198:case 36298:case 36306:case 35682:return L1;case 35679:case 36299:case 36307:return D1;case 35680:case 36300:case 36308:case 36293:return U1;case 36289:case 36303:case 36311:case 36292:return N1}}function O1(n,t){n.uniform1fv(this.addr,t)}function B1(n,t){let e=zr(t,this.size,2);n.uniform2fv(this.addr,e)}function z1(n,t){let e=zr(t,this.size,3);n.uniform3fv(this.addr,e)}function k1(n,t){let e=zr(t,this.size,4);n.uniform4fv(this.addr,e)}function H1(n,t){let e=zr(t,this.size,4);n.uniformMatrix2fv(this.addr,!1,e)}function V1(n,t){let e=zr(t,this.size,9);n.uniformMatrix3fv(this.addr,!1,e)}function G1(n,t){let e=zr(t,this.size,16);n.uniformMatrix4fv(this.addr,!1,e)}function W1(n,t){n.uniform1iv(this.addr,t)}function X1(n,t){n.uniform2iv(this.addr,t)}function q1(n,t){n.uniform3iv(this.addr,t)}function Y1(n,t){n.uniform4iv(this.addr,t)}function Z1(n,t){n.uniform1uiv(this.addr,t)}function J1(n,t){n.uniform2uiv(this.addr,t)}function $1(n,t){n.uniform3uiv(this.addr,t)}function K1(n,t){n.uniform4uiv(this.addr,t)}function j1(n,t,e){let i=this.cache,s=t.length,r=oc(e,s);nn(i,r)||(n.uniform1iv(this.addr,r),sn(i,r));let o;this.type===n.SAMPLER_2D_SHADOW?o=Wh:o=Of;for(let a=0;a!==s;++a)e.setTexture2D(t[a]||o,r[a])}function Q1(n,t,e){let i=this.cache,s=t.length,r=oc(e,s);nn(i,r)||(n.uniform1iv(this.addr,r),sn(i,r));for(let o=0;o!==s;++o)e.setTexture3D(t[o]||zf,r[o])}function tx(n,t,e){let i=this.cache,s=t.length,r=oc(e,s);nn(i,r)||(n.uniform1iv(this.addr,r),sn(i,r));for(let o=0;o!==s;++o)e.setTextureCube(t[o]||kf,r[o])}function ex(n,t,e){let i=this.cache,s=t.length,r=oc(e,s);nn(i,r)||(n.uniform1iv(this.addr,r),sn(i,r));for(let o=0;o!==s;++o)e.setTexture2DArray(t[o]||Bf,r[o])}function nx(n){switch(n){case 5126:return O1;case 35664:return B1;case 35665:return z1;case 35666:return k1;case 35674:return H1;case 35675:return V1;case 35676:return G1;case 5124:case 35670:return W1;case 35667:case 35671:return X1;case 35668:case 35672:return q1;case 35669:case 35673:return Y1;case 5125:return Z1;case 36294:return J1;case 36295:return $1;case 36296:return K1;case 35678:case 36198:case 36298:case 36306:case 35682:return j1;case 35679:case 36299:case 36307:return Q1;case 35680:case 36300:case 36308:case 36293:return tx;case 36289:case 36303:case 36311:case 36292:return ex}}var Xh=class{constructor(t,e,i){this.id=t,this.addr=i,this.cache=[],this.type=e.type,this.setValue=F1(e.type)}},qh=class{constructor(t,e,i){this.id=t,this.addr=i,this.cache=[],this.type=e.type,this.size=e.size,this.setValue=nx(e.type)}},Yh=class{constructor(t){this.id=t,this.seq=[],this.map={}}setValue(t,e,i){let s=this.seq;for(let r=0,o=s.length;r!==o;++r){let a=s[r];a.setValue(t,e[a.id],i)}}},Vh=/(\w+)(\])?(\[|\.)?/g;function bf(n,t){n.seq.push(t),n.map[t.id]=t}function ix(n,t,e){let i=n.name,s=i.length;for(Vh.lastIndex=0;;){let r=Vh.exec(i),o=Vh.lastIndex,a=r[1],l=r[2]==="]",c=r[3];if(l&&(a=a|0),c===void 0||c==="["&&o+2===s){bf(e,c===void 0?new Xh(a,n,t):new qh(a,n,t));break}else{let u=e.map[a];u===void 0&&(u=new Yh(a),bf(e,u)),e=u}}}var Br=class{constructor(t,e){this.seq=[],this.map={};let i=t.getProgramParameter(e,t.ACTIVE_UNIFORMS);for(let o=0;o<i;++o){let a=t.getActiveUniform(e,o),l=t.getUniformLocation(e,a.name);ix(a,l,this)}let s=[],r=[];for(let o of this.seq)o.type===t.SAMPLER_2D_SHADOW||o.type===t.SAMPLER_CUBE_SHADOW||o.type===t.SAMPLER_2D_ARRAY_SHADOW?s.push(o):r.push(o);s.length>0&&(this.seq=s.concat(r))}setValue(t,e,i,s){let r=this.map[e];r!==void 0&&r.setValue(t,i,s)}setOptional(t,e,i){let s=e[i];s!==void 0&&this.setValue(t,i,s)}static upload(t,e,i,s){for(let r=0,o=e.length;r!==o;++r){let a=e[r],l=i[a.id];l.needsUpdate!==!1&&a.setValue(t,l.value,s)}}static seqWithValue(t,e){let i=[];for(let s=0,r=t.length;s!==r;++s){let o=t[s];o.id in e&&i.push(o)}return i}};function Ef(n,t,e){let i=n.createShader(t);return n.shaderSource(i,e),n.compileShader(i),i}var sx=37297,rx=0;function ox(n,t){let e=n.split(`
`),i=[],s=Math.max(t-6,0),r=Math.min(t+6,e.length);for(let o=s;o<r;o++){let a=o+1;i.push(`${a===t?">":" "} ${a}: ${e[o]}`)}return i.join(`
`)}var Tf=new Qt;function ax(n){de._getMatrix(Tf,de.workingColorSpace,n);let t=`mat3( ${Tf.elements.map(e=>e.toFixed(4))} )`;switch(de.getTransfer(n)){case oo:return[t,"LinearTransferOETF"];case we:return[t,"sRGBTransferOETF"];default:return Yt("WebGLProgram: Unsupported color space: ",n),[t,"LinearTransferOETF"]}}function wf(n,t,e){let i=n.getShaderParameter(t,n.COMPILE_STATUS),r=(n.getShaderInfoLog(t)||"").trim();if(i&&r==="")return"";let o=/ERROR: 0:(\d+)/.exec(r);if(o){let a=parseInt(o[1]);return e.toUpperCase()+`

`+r+`

`+ox(n.getShaderSource(t),a)}else return r}function lx(n,t){let e=ax(t);return[`vec4 ${n}( vec4 value ) {`,`	return ${e[1]}( vec4( value.rgb * ${e[0]}, value.a ) );`,"}"].join(`
`)}var cx={[gh]:"Linear",[_h]:"Reinhard",[xh]:"Cineon",[yh]:"ACESFilmic",[Mh]:"AgX",[Sh]:"Neutral",[vh]:"Custom"};function hx(n,t){let e=cx[t];return e===void 0?(Yt("WebGLProgram: Unsupported toneMapping:",t),"vec3 "+n+"( vec3 color ) { return LinearToneMapping( color ); }"):"vec3 "+n+"( vec3 color ) { return "+e+"ToneMapping( color ); }"}var ec=new D;function ux(){de.getLuminanceCoefficients(ec);let n=ec.x.toFixed(4),t=ec.y.toFixed(4),e=ec.z.toFixed(4);return["float luminance( const in vec3 rgb ) {",`	const vec3 weights = vec3( ${n}, ${t}, ${e} );`,"	return dot( weights, rgb );","}"].join(`
`)}function dx(n){return[n.extensionClipCullDistance?"#extension GL_ANGLE_clip_cull_distance : require":"",n.extensionMultiDraw?"#extension GL_ANGLE_multi_draw : require":""].filter(Go).join(`
`)}function fx(n){let t=[];for(let e in n){let i=n[e];i!==!1&&t.push("#define "+e+" "+i)}return t.join(`
`)}function px(n,t){let e={},i=n.getProgramParameter(t,n.ACTIVE_ATTRIBUTES);for(let s=0;s<i;s++){let r=n.getActiveAttrib(t,s),o=r.name,a=1;r.type===n.FLOAT_MAT2&&(a=2),r.type===n.FLOAT_MAT3&&(a=3),r.type===n.FLOAT_MAT4&&(a=4),e[o]={type:r.type,location:n.getAttribLocation(t,o),locationSize:a}}return e}function Go(n){return n!==""}function Af(n,t){let e=t.numSpotLightShadows+t.numSpotLightMaps-t.numSpotLightShadowsWithMaps;return n.replace(/NUM_SUN_LIGHTS/g,t.numSunLights).replace(/NUM_DIR_LIGHTS/g,t.numDirLights).replace(/NUM_SPOT_LIGHTS/g,t.numSpotLights).replace(/NUM_SPOT_LIGHT_MAPS/g,t.numSpotLightMaps).replace(/NUM_SPOT_LIGHT_COORDS/g,e).replace(/NUM_RECT_AREA_LIGHTS/g,t.numRectAreaLights).replace(/NUM_POINT_LIGHTS/g,t.numPointLights).replace(/NUM_HEMI_LIGHTS/g,t.numHemiLights).replace(/NUM_SUN_LIGHT_SHADOWS/g,t.numSunLightShadows).replace(/NUM_DIR_LIGHT_SHADOWS/g,t.numDirLightShadows).replace(/NUM_SPOT_LIGHT_SHADOWS_WITH_MAPS/g,t.numSpotLightShadowsWithMaps).replace(/NUM_SPOT_LIGHT_SHADOWS/g,t.numSpotLightShadows).replace(/NUM_POINT_LIGHT_SHADOWS/g,t.numPointLightShadows)}function Rf(n,t){return n.replace(/NUM_CLIPPING_PLANES/g,t.numClippingPlanes).replace(/UNION_CLIPPING_PLANES/g,t.numClippingPlanes-t.numClipIntersection)}var mx=/^[ \t]*#include +<([\w\d./]+)>/gm;function Zh(n){return n.replace(mx,_x)}var gx=new Map;function _x(n,t){let e=ae[t];if(e===void 0){let i=gx.get(t);if(i!==void 0)e=ae[i],Yt('WebGLRenderer: Shader chunk "%s" has been deprecated. Use "%s" instead.',t,i);else throw new Error("THREE.WebGLProgram: Can not resolve #include <"+t+">")}return Zh(e)}var xx=/#pragma unroll_loop_start\s+for\s*\(\s*int\s+i\s*=\s*(\d+)\s*;\s*i\s*<\s*(\d+)\s*;\s*i\s*\+\+\s*\)\s*{([\s\S]+?)}\s+#pragma unroll_loop_end/g;function Cf(n){return n.replace(xx,yx)}function yx(n,t,e,i){let s="";for(let r=parseInt(t);r<parseInt(e);r++)s+=i.replace(/\[\s*i\s*\]/g,"[ "+r+" ]").replace(/UNROLLED_LOOP_INDEX/g,r);return s}function Pf(n){let t=`precision ${n.precision} float;
	precision ${n.precision} int;
	precision ${n.precision} sampler2D;
	precision ${n.precision} samplerCube;
	precision ${n.precision} sampler3D;
	precision ${n.precision} sampler2DArray;
	precision ${n.precision} sampler2DShadow;
	precision ${n.precision} samplerCubeShadow;
	precision ${n.precision} sampler2DArrayShadow;
	precision ${n.precision} isampler2D;
	precision ${n.precision} isampler3D;
	precision ${n.precision} isamplerCube;
	precision ${n.precision} isampler2DArray;
	precision ${n.precision} usampler2D;
	precision ${n.precision} usampler3D;
	precision ${n.precision} usamplerCube;
	precision ${n.precision} usampler2DArray;
	`;return n.precision==="highp"?t+=`
#define HIGH_PRECISION`:n.precision==="mediump"?t+=`
#define MEDIUM_PRECISION`:n.precision==="lowp"&&(t+=`
#define LOW_PRECISION`),t}var vx={[ms]:"SHADOWMAP_TYPE_PCF",[Ir]:"SHADOWMAP_TYPE_VSM"};function Mx(n){return vx[n.shadowMapType]||"SHADOWMAP_TYPE_BASIC"}var Sx={[gs]:"ENVMAP_TYPE_CUBE",[Bs]:"ENVMAP_TYPE_CUBE",[Io]:"ENVMAP_TYPE_CUBE_UV"};function bx(n){return n.envMap===!1?"ENVMAP_TYPE_CUBE":Sx[n.envMapMode]||"ENVMAP_TYPE_CUBE"}var Ex={[Bs]:"ENVMAP_MODE_REFRACTION"};function Tx(n){return n.envMap===!1?"ENVMAP_MODE_REFLECTION":Ex[n.envMapMode]||"ENVMAP_MODE_REFLECTION"}var wx={[mh]:"ENVMAP_BLENDING_MULTIPLY",[Vd]:"ENVMAP_BLENDING_MIX",[Gd]:"ENVMAP_BLENDING_ADD"};function Ax(n){return n.envMap===!1?"ENVMAP_BLENDING_NONE":wx[n.combine]||"ENVMAP_BLENDING_NONE"}function Rx(n){let t=n.envMapCubeUVHeight;if(t===null)return null;let e=Math.log2(t)-2,i=1/t;return{texelWidth:1/(3*Math.max(Math.pow(2,e),112)),texelHeight:i,maxMip:e}}function Cx(n,t,e,i){let s=n.getContext(),r=e.defines,o=e.vertexShader,a=e.fragmentShader,l=Mx(e),c=bx(e),h=Tx(e),u=Ax(e),d=Rx(e),f=dx(e),p=fx(r),_=s.createProgram(),m,g,y=e.glslVersion?"#version "+e.glslVersion+`
`:"";e.isRawShaderMaterial?(m=["#define SHADER_TYPE "+e.shaderType,"#define SHADER_NAME "+e.shaderName,p].filter(Go).join(`
`),m.length>0&&(m+=`
`),g=["#define SHADER_TYPE "+e.shaderType,"#define SHADER_NAME "+e.shaderName,p].filter(Go).join(`
`),g.length>0&&(g+=`
`)):(m=[Pf(e),"#define SHADER_TYPE "+e.shaderType,"#define SHADER_NAME "+e.shaderName,p,e.extensionClipCullDistance?"#define USE_CLIP_DISTANCE":"",e.batching?"#define USE_BATCHING":"",e.batchingColor?"#define USE_BATCHING_COLOR":"",e.instancing?"#define USE_INSTANCING":"",e.instancingColor?"#define USE_INSTANCING_COLOR":"",e.instancingMorph?"#define USE_INSTANCING_MORPH":"",e.useFog&&e.fog?"#define USE_FOG":"",e.useFog&&e.fogExp2?"#define FOG_EXP2":"",e.map?"#define USE_MAP":"",e.envMap?"#define USE_ENVMAP":"",e.envMap?"#define "+h:"",e.lightMap?"#define USE_LIGHTMAP":"",e.aoMap?"#define USE_AOMAP":"",e.bumpMap?"#define USE_BUMPMAP":"",e.normalMap?"#define USE_NORMALMAP":"",e.normalMapObjectSpace?"#define USE_NORMALMAP_OBJECTSPACE":"",e.normalMapTangentSpace?"#define USE_NORMALMAP_TANGENTSPACE":"",e.displacementMap?"#define USE_DISPLACEMENTMAP":"",e.emissiveMap?"#define USE_EMISSIVEMAP":"",e.anisotropy?"#define USE_ANISOTROPY":"",e.anisotropyMap?"#define USE_ANISOTROPYMAP":"",e.clearcoatMap?"#define USE_CLEARCOATMAP":"",e.clearcoatRoughnessMap?"#define USE_CLEARCOAT_ROUGHNESSMAP":"",e.clearcoatNormalMap?"#define USE_CLEARCOAT_NORMALMAP":"",e.iridescenceMap?"#define USE_IRIDESCENCEMAP":"",e.iridescenceThicknessMap?"#define USE_IRIDESCENCE_THICKNESSMAP":"",e.specularMap?"#define USE_SPECULARMAP":"",e.specularColorMap?"#define USE_SPECULAR_COLORMAP":"",e.specularIntensityMap?"#define USE_SPECULAR_INTENSITYMAP":"",e.roughnessMap?"#define USE_ROUGHNESSMAP":"",e.metalnessMap?"#define USE_METALNESSMAP":"",e.alphaMap?"#define USE_ALPHAMAP":"",e.alphaHash?"#define USE_ALPHAHASH":"",e.transmission?"#define USE_TRANSMISSION":"",e.transmissionMap?"#define USE_TRANSMISSIONMAP":"",e.thicknessMap?"#define USE_THICKNESSMAP":"",e.sheenColorMap?"#define USE_SHEEN_COLORMAP":"",e.sheenRoughnessMap?"#define USE_SHEEN_ROUGHNESSMAP":"",e.mapUv?"#define MAP_UV "+e.mapUv:"",e.alphaMapUv?"#define ALPHAMAP_UV "+e.alphaMapUv:"",e.lightMapUv?"#define LIGHTMAP_UV "+e.lightMapUv:"",e.aoMapUv?"#define AOMAP_UV "+e.aoMapUv:"",e.emissiveMapUv?"#define EMISSIVEMAP_UV "+e.emissiveMapUv:"",e.bumpMapUv?"#define BUMPMAP_UV "+e.bumpMapUv:"",e.normalMapUv?"#define NORMALMAP_UV "+e.normalMapUv:"",e.displacementMapUv?"#define DISPLACEMENTMAP_UV "+e.displacementMapUv:"",e.metalnessMapUv?"#define METALNESSMAP_UV "+e.metalnessMapUv:"",e.roughnessMapUv?"#define ROUGHNESSMAP_UV "+e.roughnessMapUv:"",e.anisotropyMapUv?"#define ANISOTROPYMAP_UV "+e.anisotropyMapUv:"",e.clearcoatMapUv?"#define CLEARCOATMAP_UV "+e.clearcoatMapUv:"",e.clearcoatNormalMapUv?"#define CLEARCOAT_NORMALMAP_UV "+e.clearcoatNormalMapUv:"",e.clearcoatRoughnessMapUv?"#define CLEARCOAT_ROUGHNESSMAP_UV "+e.clearcoatRoughnessMapUv:"",e.iridescenceMapUv?"#define IRIDESCENCEMAP_UV "+e.iridescenceMapUv:"",e.iridescenceThicknessMapUv?"#define IRIDESCENCE_THICKNESSMAP_UV "+e.iridescenceThicknessMapUv:"",e.sheenColorMapUv?"#define SHEEN_COLORMAP_UV "+e.sheenColorMapUv:"",e.sheenRoughnessMapUv?"#define SHEEN_ROUGHNESSMAP_UV "+e.sheenRoughnessMapUv:"",e.specularMapUv?"#define SPECULARMAP_UV "+e.specularMapUv:"",e.specularColorMapUv?"#define SPECULAR_COLORMAP_UV "+e.specularColorMapUv:"",e.specularIntensityMapUv?"#define SPECULAR_INTENSITYMAP_UV "+e.specularIntensityMapUv:"",e.transmissionMapUv?"#define TRANSMISSIONMAP_UV "+e.transmissionMapUv:"",e.thicknessMapUv?"#define THICKNESSMAP_UV "+e.thicknessMapUv:"",e.vertexTangents&&e.flatShading===!1?"#define USE_TANGENT":"",e.vertexNormals?"#define HAS_NORMAL":"",e.vertexColors?"#define USE_COLOR":"",e.vertexAlphas?"#define USE_COLOR_ALPHA":"",e.vertexUv1s?"#define USE_UV1":"",e.vertexUv2s?"#define USE_UV2":"",e.vertexUv3s?"#define USE_UV3":"",e.pointsUvs?"#define USE_POINTS_UV":"",e.flatShading?"#define FLAT_SHADED":"",e.skinning?"#define USE_SKINNING":"",e.morphTargets?"#define USE_MORPHTARGETS":"",e.morphNormals&&e.flatShading===!1?"#define USE_MORPHNORMALS":"",e.morphColors?"#define USE_MORPHCOLORS":"",e.morphTargetsCount>0?"#define MORPHTARGETS_TEXTURE_STRIDE "+e.morphTextureStride:"",e.morphTargetsCount>0?"#define MORPHTARGETS_COUNT "+e.morphTargetsCount:"",e.doubleSided?"#define DOUBLE_SIDED":"",e.flipSided?"#define FLIP_SIDED":"",e.shadowMapEnabled?"#define USE_SHADOWMAP":"",e.shadowMapEnabled?"#define "+l:"",e.sizeAttenuation?"#define USE_SIZEATTENUATION":"",e.numLightProbes>0?"#define USE_LIGHT_PROBES":"",e.logarithmicDepthBuffer?"#define USE_LOGARITHMIC_DEPTH_BUFFER":"",e.reversedDepthBuffer?"#define USE_REVERSED_DEPTH_BUFFER":"","uniform mat4 modelMatrix;","uniform mat4 modelViewMatrix;","uniform mat4 projectionMatrix;","uniform mat4 viewMatrix;","uniform mat3 normalMatrix;","uniform vec3 cameraPosition;","uniform bool isOrthographic;","#ifdef USE_INSTANCING","	attribute mat4 instanceMatrix;","#endif","#ifdef USE_INSTANCING_COLOR","	attribute vec3 instanceColor;","#endif","#ifdef USE_INSTANCING_MORPH","	uniform sampler2D morphTexture;","#endif","attribute vec3 position;","attribute vec3 normal;","attribute vec2 uv;","#ifdef USE_UV1","	attribute vec2 uv1;","#endif","#ifdef USE_UV2","	attribute vec2 uv2;","#endif","#ifdef USE_UV3","	attribute vec2 uv3;","#endif","#ifdef USE_TANGENT","	attribute vec4 tangent;","#endif","#if defined( USE_COLOR_ALPHA )","	attribute vec4 color;","#elif defined( USE_COLOR )","	attribute vec3 color;","#endif","#ifdef USE_SKINNING","	attribute vec4 skinIndex;","	attribute vec4 skinWeight;","#endif",`
`].filter(Go).join(`
`),g=[Pf(e),"#define SHADER_TYPE "+e.shaderType,"#define SHADER_NAME "+e.shaderName,p,e.useFog&&e.fog?"#define USE_FOG":"",e.useFog&&e.fogExp2?"#define FOG_EXP2":"",e.alphaToCoverage?"#define ALPHA_TO_COVERAGE":"",e.map?"#define USE_MAP":"",e.matcap?"#define USE_MATCAP":"",e.envMap?"#define USE_ENVMAP":"",e.envMap?"#define "+c:"",e.envMap?"#define "+h:"",e.envMap?"#define "+u:"",d?"#define CUBEUV_TEXEL_WIDTH "+d.texelWidth:"",d?"#define CUBEUV_TEXEL_HEIGHT "+d.texelHeight:"",d?"#define CUBEUV_MAX_MIP "+d.maxMip+".0":"",e.lightMap?"#define USE_LIGHTMAP":"",e.aoMap?"#define USE_AOMAP":"",e.bumpMap?"#define USE_BUMPMAP":"",e.normalMap?"#define USE_NORMALMAP":"",e.normalMapObjectSpace?"#define USE_NORMALMAP_OBJECTSPACE":"",e.normalMapTangentSpace?"#define USE_NORMALMAP_TANGENTSPACE":"",e.packedNormalMap?"#define USE_PACKED_NORMALMAP":"",e.emissiveMap?"#define USE_EMISSIVEMAP":"",e.anisotropy?"#define USE_ANISOTROPY":"",e.anisotropyMap?"#define USE_ANISOTROPYMAP":"",e.clearcoat?"#define USE_CLEARCOAT":"",e.clearcoatMap?"#define USE_CLEARCOATMAP":"",e.clearcoatRoughnessMap?"#define USE_CLEARCOAT_ROUGHNESSMAP":"",e.clearcoatNormalMap?"#define USE_CLEARCOAT_NORMALMAP":"",e.dispersion?"#define USE_DISPERSION":"",e.retroreflection?"#define USE_RETROREFLECTION":"",e.iridescence?"#define USE_IRIDESCENCE":"",e.iridescenceMap?"#define USE_IRIDESCENCEMAP":"",e.iridescenceThicknessMap?"#define USE_IRIDESCENCE_THICKNESSMAP":"",e.specularMap?"#define USE_SPECULARMAP":"",e.specularColorMap?"#define USE_SPECULAR_COLORMAP":"",e.specularIntensityMap?"#define USE_SPECULAR_INTENSITYMAP":"",e.roughnessMap?"#define USE_ROUGHNESSMAP":"",e.metalnessMap?"#define USE_METALNESSMAP":"",e.alphaMap?"#define USE_ALPHAMAP":"",e.alphaTest?"#define USE_ALPHATEST":"",e.alphaHash?"#define USE_ALPHAHASH":"",e.sheen?"#define USE_SHEEN":"",e.sheenColorMap?"#define USE_SHEEN_COLORMAP":"",e.sheenRoughnessMap?"#define USE_SHEEN_ROUGHNESSMAP":"",e.transmission?"#define USE_TRANSMISSION":"",e.transmissionMap?"#define USE_TRANSMISSIONMAP":"",e.thicknessMap?"#define USE_THICKNESSMAP":"",e.vertexTangents&&e.flatShading===!1?"#define USE_TANGENT":"",e.vertexColors||e.instancingColor?"#define USE_COLOR":"",e.vertexAlphas||e.batchingColor?"#define USE_COLOR_ALPHA":"",e.vertexUv1s?"#define USE_UV1":"",e.vertexUv2s?"#define USE_UV2":"",e.vertexUv3s?"#define USE_UV3":"",e.pointsUvs?"#define USE_POINTS_UV":"",e.gradientMap?"#define USE_GRADIENTMAP":"",e.flatShading?"#define FLAT_SHADED":"",e.doubleSided?"#define DOUBLE_SIDED":"",e.flipSided?"#define FLIP_SIDED":"",e.shadowMapEnabled?"#define USE_SHADOWMAP":"",e.shadowMapEnabled?"#define "+l:"",e.premultipliedAlpha?"#define PREMULTIPLIED_ALPHA":"",e.numLightProbes>0?"#define USE_LIGHT_PROBES":"",e.numLightProbeGrids>0?"#define USE_LIGHT_PROBES_GRID":"",e.decodeVideoTexture?"#define DECODE_VIDEO_TEXTURE":"",e.decodeVideoTextureEmissive?"#define DECODE_VIDEO_TEXTURE_EMISSIVE":"",e.logarithmicDepthBuffer?"#define USE_LOGARITHMIC_DEPTH_BUFFER":"",e.reversedDepthBuffer?"#define USE_REVERSED_DEPTH_BUFFER":"","uniform mat4 viewMatrix;","uniform vec3 cameraPosition;","uniform bool isOrthographic;",e.toneMapping!==Yn?"#define TONE_MAPPING":"",e.toneMapping!==Yn?ae.tonemapping_pars_fragment:"",e.toneMapping!==Yn?hx("toneMapping",e.toneMapping):"",e.dithering?"#define DITHERING":"",e.opaque?"#define OPAQUE":"",ae.colorspace_pars_fragment,lx("linearToOutputTexel",e.outputColorSpace),ux(),e.useDepthPacking?"#define DEPTH_PACKING "+e.depthPacking:"",`
`].filter(Go).join(`
`)),o=Zh(o),o=Af(o,e),o=Rf(o,e),a=Zh(a),a=Af(a,e),a=Rf(a,e),o=Cf(o),a=Cf(a),e.isRawShaderMaterial!==!0&&(y=`#version 300 es
`,m=[f,"#define attribute in","#define varying out","#define texture2D texture"].join(`
`)+`
`+m,g=["#define varying in",e.glslVersion===Ph?"":"layout(location = 0) out highp vec4 pc_fragColor;",e.glslVersion===Ph?"":"#define gl_FragColor pc_fragColor","#define gl_FragDepthEXT gl_FragDepth","#define texture2D texture","#define textureCube texture","#define texture2DProj textureProj","#define texture2DLodEXT textureLod","#define texture2DProjLodEXT textureProjLod","#define textureCubeLodEXT textureLod","#define texture2DGradEXT textureGrad","#define texture2DProjGradEXT textureProjGrad","#define textureCubeGradEXT textureGrad"].join(`
`)+`
`+g);let b=y+m+o,x=y+g+a,S=Ef(s,s.VERTEX_SHADER,b),E=Ef(s,s.FRAGMENT_SHADER,x);s.attachShader(_,S),s.attachShader(_,E),e.index0AttributeName!==void 0?s.bindAttribLocation(_,0,e.index0AttributeName):e.hasPositionAttribute===!0&&s.bindAttribLocation(_,0,"position"),s.linkProgram(_);function C(L){if(n.debug.checkShaderErrors){let U=s.getProgramInfoLog(_)||"",P=s.getShaderInfoLog(S)||"",I=s.getShaderInfoLog(E)||"",z=U.trim(),H=P.trim(),X=I.trim(),rt=!0,J=!0;if(s.getProgramParameter(_,s.LINK_STATUS)===!1)if(rt=!1,typeof n.debug.onShaderError=="function")n.debug.onShaderError(s,_,S,E);else{let tt=wf(s,S,"vertex"),et=wf(s,E,"fragment");Jt("WebGLProgram: Shader Error "+s.getError()+" - VALIDATE_STATUS "+s.getProgramParameter(_,s.VALIDATE_STATUS)+`

Material Name: `+L.name+`
Material Type: `+L.type+`

Program Info Log: `+z+`
`+tt+`
`+et)}else z!==""?Yt("WebGLProgram: Program Info Log:",z):(H===""||X==="")&&(J=!1);J&&(L.diagnostics={runnable:rt,programLog:z,vertexShader:{log:H,prefix:m},fragmentShader:{log:X,prefix:g}})}s.deleteShader(S),s.deleteShader(E),v=new Br(s,_),w=px(s,_)}let v;this.getUniforms=function(){return v===void 0&&C(this),v};let w;this.getAttributes=function(){return w===void 0&&C(this),w};let A=e.rendererExtensionParallelShaderCompile===!1;return this.isReady=function(){return A===!1&&(A=s.getProgramParameter(_,sx)),A},this.destroy=function(){i.releaseStatesOfProgram(this),s.deleteProgram(_),this.program=void 0},this.type=e.shaderType,this.name=e.shaderName,this.id=rx++,this.cacheKey=t,this.usedTimes=1,this.program=_,this.vertexShader=S,this.fragmentShader=E,this}var Px=0,Jh=class{constructor(){this.shaderCache=new Map,this.materialCache=new Map}update(t,e,i){let s=this._getShaderCacheForMaterial(t);return s.has(e)===!1&&(s.add(e),e.usedTimes++),s.has(i)===!1&&(s.add(i),i.usedTimes++),this}remove(t){let e=this.materialCache.get(t);for(let i of e)i.usedTimes--,i.usedTimes===0&&this.shaderCache.delete(i.code);return this.materialCache.delete(t),this}getVertexShaderStage(t){return this._getShaderStage(t.vertexShader)}getFragmentShaderStage(t){return this._getShaderStage(t.fragmentShader)}dispose(){this.shaderCache.clear(),this.materialCache.clear()}_getShaderCacheForMaterial(t){let e=this.materialCache,i=e.get(t);return i===void 0&&(i=new Set,e.set(t,i)),i}_getShaderStage(t){let e=this.shaderCache,i=e.get(t);return i===void 0&&(i=new $h(t),e.set(t,i)),i}},$h=class{constructor(t){this.id=Px++,this.code=t,this.usedTimes=0}};function Ix(n){return n===xs||n===Oo||n===Bo}function Lx(n,t,e,i,s,r){let o=new yr,a=new Jh,l=new Set,c=[],h=new Map,u=i.logarithmicDepthBuffer,d=i.precision,f={MeshDepthMaterial:"depth",MeshDistanceMaterial:"distance",MeshNormalMaterial:"normal",MeshBasicMaterial:"basic",MeshLambertMaterial:"lambert",MeshPhongMaterial:"phong",MeshToonMaterial:"toon",MeshStandardMaterial:"physical",MeshPhysicalMaterial:"physical",MeshMatcapMaterial:"matcap",LineBasicMaterial:"basic",LineDashedMaterial:"dashed",PointsMaterial:"points",ShadowMaterial:"shadow",SpriteMaterial:"sprite"};function p(v){return l.add(v),v===0?"uv":`uv${v}`}function _(v,w,A,L,U,P){let I=L.fog,z=U.geometry,H=v.isMeshStandardMaterial||v.isMeshLambertMaterial||v.isMeshPhongMaterial?L.environment:null,X=v.isMeshStandardMaterial||v.isMeshLambertMaterial&&!v.envMap||v.isMeshPhongMaterial&&!v.envMap,rt=t.get(v.envMap||H,X),J=rt&&rt.mapping===Io?rt.image.height:null,tt=f[v.type];v.precision!==null&&(d=i.getMaxPrecision(v.precision),d!==v.precision&&Yt("WebGLProgram.getParameters:",v.precision,"not supported, using",d,"instead."));let et=z.morphAttributes.position||z.morphAttributes.normal||z.morphAttributes.color,Lt=et!==void 0?et.length:0,Ct=0;z.morphAttributes.position!==void 0&&(Ct=1),z.morphAttributes.normal!==void 0&&(Ct=2),z.morphAttributes.color!==void 0&&(Ct=3);let se,ee,re,K;if(tt){let be=Li[tt];se=be.vertexShader,ee=be.fragmentShader}else{se=v.vertexShader,ee=v.fragmentShader;let be=a.getVertexShaderStage(v),ge=a.getFragmentShaderStage(v);a.update(v,be,ge),re=be.id,K=ge.id}let nt=n.getRenderTarget(),bt=n.state.buffers.depth.getReversed(),Xt=U.isInstancedMesh===!0,St=U.isBatchedMesh===!0,qt=!!v.map,le=!!v.matcap,it=!!rt,ct=!!v.aoMap,dt=!!v.lightMap,ft=!!v.bumpMap&&v.wireframe===!1,yt=!!v.normalMap,Bt=!!v.displacementMap,Vt=!!v.emissiveMap,Zt=!!v.metalnessMap,$t=!!v.roughnessMap,N=v.anisotropy>0,_e=v.clearcoat>0,ie=v.dispersion>0,R=v.retroreflectivity>0,M=v.iridescence>0,k=v.sheen>0,W=v.transmission>0,$=N&&!!v.anisotropyMap,mt=_e&&!!v.clearcoatMap,gt=_e&&!!v.clearcoatNormalMap,j=_e&&!!v.clearcoatRoughnessMap,st=M&&!!v.iridescenceMap,Mt=M&&!!v.iridescenceThicknessMap,zt=k&&!!v.sheenColorMap,Et=k&&!!v.sheenRoughnessMap,q=!!v.specularMap,ot=!!v.specularColorMap,ut=!!v.specularIntensityMap,Nt=W&&!!v.transmissionMap,F=W&&!!v.thicknessMap,lt=!!v.gradientMap,O=!!v.alphaMap,_t=v.alphaTest>0,xt=!!v.alphaHash,Y=!!v.extensions,pt=Yn;v.toneMapped&&(nt===null||nt.isXRRenderTarget===!0)&&(pt=n.toneMapping);let At={shaderID:tt,shaderType:v.type,shaderName:v.name,vertexShader:se,fragmentShader:ee,defines:v.defines,customVertexShaderID:re,customFragmentShaderID:K,isRawShaderMaterial:v.isRawShaderMaterial===!0,glslVersion:v.glslVersion,precision:d,batching:St,batchingColor:St&&U._colorsTexture!==null,instancing:Xt,instancingColor:Xt&&U.instanceColor!==null,instancingMorph:Xt&&U.morphTexture!==null,outputColorSpace:nt===null?n.outputColorSpace:nt.isXRRenderTarget===!0?nt.texture.colorSpace:de.workingColorSpace,alphaToCoverage:!!v.alphaToCoverage,map:qt,matcap:le,envMap:it,envMapMode:it&&rt.mapping,envMapCubeUVHeight:J,aoMap:ct,lightMap:dt,bumpMap:ft,normalMap:yt,displacementMap:Bt,emissiveMap:Vt,normalMapObjectSpace:yt&&v.normalMapType===qd,normalMapTangentSpace:yt&&v.normalMapType===zo,packedNormalMap:yt&&v.normalMapType===zo&&Ix(v.normalMap.format),metalnessMap:Zt,roughnessMap:$t,anisotropy:N,anisotropyMap:$,clearcoat:_e,clearcoatMap:mt,clearcoatNormalMap:gt,clearcoatRoughnessMap:j,dispersion:ie,retroreflection:R,iridescence:M,iridescenceMap:st,iridescenceThicknessMap:Mt,sheen:k,sheenColorMap:zt,sheenRoughnessMap:Et,specularMap:q,specularColorMap:ot,specularIntensityMap:ut,transmission:W,transmissionMap:Nt,thicknessMap:F,gradientMap:lt,opaque:v.transparent===!1&&v.blending===Lr&&v.alphaToCoverage===!1,alphaMap:O,alphaTest:_t,alphaHash:xt,combine:v.combine,mapUv:qt&&p(v.map.channel),aoMapUv:ct&&p(v.aoMap.channel),lightMapUv:dt&&p(v.lightMap.channel),bumpMapUv:ft&&p(v.bumpMap.channel),normalMapUv:yt&&p(v.normalMap.channel),displacementMapUv:Bt&&p(v.displacementMap.channel),emissiveMapUv:Vt&&p(v.emissiveMap.channel),metalnessMapUv:Zt&&p(v.metalnessMap.channel),roughnessMapUv:$t&&p(v.roughnessMap.channel),anisotropyMapUv:$&&p(v.anisotropyMap.channel),clearcoatMapUv:mt&&p(v.clearcoatMap.channel),clearcoatNormalMapUv:gt&&p(v.clearcoatNormalMap.channel),clearcoatRoughnessMapUv:j&&p(v.clearcoatRoughnessMap.channel),iridescenceMapUv:st&&p(v.iridescenceMap.channel),iridescenceThicknessMapUv:Mt&&p(v.iridescenceThicknessMap.channel),sheenColorMapUv:zt&&p(v.sheenColorMap.channel),sheenRoughnessMapUv:Et&&p(v.sheenRoughnessMap.channel),specularMapUv:q&&p(v.specularMap.channel),specularColorMapUv:ot&&p(v.specularColorMap.channel),specularIntensityMapUv:ut&&p(v.specularIntensityMap.channel),transmissionMapUv:Nt&&p(v.transmissionMap.channel),thicknessMapUv:F&&p(v.thicknessMap.channel),alphaMapUv:O&&p(v.alphaMap.channel),vertexTangents:!!z.attributes.tangent&&(yt||N),vertexNormals:!!z.attributes.normal,vertexColors:v.vertexColors,vertexAlphas:v.vertexColors===!0&&!!z.attributes.color&&z.attributes.color.itemSize===4,pointsUvs:U.isPoints===!0&&!!z.attributes.uv&&(qt||O),fog:!!I,useFog:v.fog===!0,fogExp2:!!I&&I.isFogExp2,flatShading:v.wireframe===!1&&(v.flatShading===!0||z.attributes.normal===void 0&&yt===!1&&(v.isMeshLambertMaterial||v.isMeshPhongMaterial||v.isMeshStandardMaterial||v.isMeshPhysicalMaterial)),sizeAttenuation:v.sizeAttenuation===!0,logarithmicDepthBuffer:u,reversedDepthBuffer:bt,skinning:U.isSkinnedMesh===!0,hasPositionAttribute:z.attributes.position!==void 0,morphTargets:z.morphAttributes.position!==void 0,morphNormals:z.morphAttributes.normal!==void 0,morphColors:z.morphAttributes.color!==void 0,morphTargetsCount:Lt,morphTextureStride:Ct,numSunLights:w.sun.length,numDirLights:w.directional.length,numPointLights:w.point.length,numSpotLights:w.spot.length,numSpotLightMaps:w.spotLightMap.length,numRectAreaLights:w.rectArea.length,numHemiLights:w.hemi.length,numSunLightShadows:w.sunShadowMap.length,numDirLightShadows:w.directionalShadowMap.length,numPointLightShadows:w.pointShadowMap.length,numSpotLightShadows:w.spotShadowMap.length,numSpotLightShadowsWithMaps:w.numSpotLightShadowsWithMaps,numLightProbes:w.numLightProbes,numLightProbeGrids:P.length,numClippingPlanes:r.numPlanes,numClipIntersection:r.numIntersection,dithering:v.dithering,shadowMapEnabled:n.shadowMap.enabled&&A.length>0,shadowMapType:n.shadowMap.type,toneMapping:pt,decodeVideoTexture:qt&&v.map.isVideoTexture===!0&&de.getTransfer(v.map.colorSpace)===we,decodeVideoTextureEmissive:Vt&&v.emissiveMap.isVideoTexture===!0&&de.getTransfer(v.emissiveMap.colorSpace)===we,premultipliedAlpha:v.premultipliedAlpha,doubleSided:v.side===Ri,flipSided:v.side===Un,useDepthPacking:v.depthPacking>=0,depthPacking:v.depthPacking||0,index0AttributeName:v.index0AttributeName,extensionClipCullDistance:Y&&v.extensions.clipCullDistance===!0&&e.has("WEBGL_clip_cull_distance"),extensionMultiDraw:(Y&&v.extensions.multiDraw===!0||St)&&e.has("WEBGL_multi_draw"),rendererExtensionParallelShaderCompile:e.has("KHR_parallel_shader_compile"),customProgramCacheKey:v.customProgramCacheKey()};return At.vertexUv1s=l.has(1),At.vertexUv2s=l.has(2),At.vertexUv3s=l.has(3),l.clear(),At}function m(v){let w=[];if(v.shaderID?w.push(v.shaderID):(w.push(v.customVertexShaderID),w.push(v.customFragmentShaderID)),v.defines!==void 0)for(let A in v.defines)w.push(A),w.push(v.defines[A]);return v.isRawShaderMaterial===!1&&(g(w,v),y(w,v),w.push(n.outputColorSpace)),w.push(v.customProgramCacheKey),w.join()}function g(v,w){v.push(w.precision),v.push(w.outputColorSpace),v.push(w.envMapMode),v.push(w.envMapCubeUVHeight),v.push(w.mapUv),v.push(w.alphaMapUv),v.push(w.lightMapUv),v.push(w.aoMapUv),v.push(w.bumpMapUv),v.push(w.normalMapUv),v.push(w.displacementMapUv),v.push(w.emissiveMapUv),v.push(w.metalnessMapUv),v.push(w.roughnessMapUv),v.push(w.anisotropyMapUv),v.push(w.clearcoatMapUv),v.push(w.clearcoatNormalMapUv),v.push(w.clearcoatRoughnessMapUv),v.push(w.iridescenceMapUv),v.push(w.iridescenceThicknessMapUv),v.push(w.sheenColorMapUv),v.push(w.sheenRoughnessMapUv),v.push(w.specularMapUv),v.push(w.specularColorMapUv),v.push(w.specularIntensityMapUv),v.push(w.transmissionMapUv),v.push(w.thicknessMapUv),v.push(w.combine),v.push(w.fogExp2),v.push(w.sizeAttenuation),v.push(w.morphTargetsCount),v.push(w.morphAttributeCount),v.push(w.numSunLights),v.push(w.numDirLights),v.push(w.numPointLights),v.push(w.numSpotLights),v.push(w.numSpotLightMaps),v.push(w.numHemiLights),v.push(w.numRectAreaLights),v.push(w.numSunLightShadows),v.push(w.numDirLightShadows),v.push(w.numPointLightShadows),v.push(w.numSpotLightShadows),v.push(w.numSpotLightShadowsWithMaps),v.push(w.numLightProbes),v.push(w.shadowMapType),v.push(w.toneMapping),v.push(w.numClippingPlanes),v.push(w.numClipIntersection),v.push(w.depthPacking)}function y(v,w){o.disableAll(),w.instancing&&o.enable(0),w.instancingColor&&o.enable(1),w.instancingMorph&&o.enable(2),w.matcap&&o.enable(3),w.envMap&&o.enable(4),w.normalMapObjectSpace&&o.enable(5),w.normalMapTangentSpace&&o.enable(6),w.clearcoat&&o.enable(7),w.iridescence&&o.enable(8),w.alphaTest&&o.enable(9),w.vertexColors&&o.enable(10),w.vertexAlphas&&o.enable(11),w.vertexUv1s&&o.enable(12),w.vertexUv2s&&o.enable(13),w.vertexUv3s&&o.enable(14),w.vertexTangents&&o.enable(15),w.anisotropy&&o.enable(16),w.alphaHash&&o.enable(17),w.batching&&o.enable(18),w.dispersion&&o.enable(19),w.retroreflection&&o.enable(24),w.batchingColor&&o.enable(20),w.gradientMap&&o.enable(21),w.packedNormalMap&&o.enable(22),w.vertexNormals&&o.enable(23),v.push(o.mask),o.disableAll(),w.fog&&o.enable(0),w.useFog&&o.enable(1),w.flatShading&&o.enable(2),w.logarithmicDepthBuffer&&o.enable(3),w.reversedDepthBuffer&&o.enable(4),w.skinning&&o.enable(5),w.morphTargets&&o.enable(6),w.morphNormals&&o.enable(7),w.morphColors&&o.enable(8),w.premultipliedAlpha&&o.enable(9),w.shadowMapEnabled&&o.enable(10),w.doubleSided&&o.enable(11),w.flipSided&&o.enable(12),w.useDepthPacking&&o.enable(13),w.dithering&&o.enable(14),w.transmission&&o.enable(15),w.sheen&&o.enable(16),w.opaque&&o.enable(17),w.pointsUvs&&o.enable(18),w.decodeVideoTexture&&o.enable(19),w.decodeVideoTextureEmissive&&o.enable(20),w.alphaToCoverage&&o.enable(21),w.numLightProbeGrids>0&&o.enable(22),w.hasPositionAttribute&&o.enable(23),v.push(o.mask)}function b(v){let w=f[v.type],A;if(w){let L=Li[w];A=uf.clone(L.uniforms)}else A=v.uniforms;return A}function x(v,w){let A=h.get(w);return A!==void 0?++A.usedTimes:(A=new Cx(n,w,v,s),c.push(A),h.set(w,A)),A}function S(v){if(--v.usedTimes===0){let w=c.indexOf(v);c[w]=c[c.length-1],c.pop(),h.delete(v.cacheKey),v.destroy()}}function E(v){a.remove(v)}function C(){a.dispose()}return{getParameters:_,getProgramCacheKey:m,getUniforms:b,acquireProgram:x,releaseProgram:S,releaseShaderCache:E,programs:c,dispose:C}}function Dx(){let n=new WeakMap;function t(o){return n.has(o)}function e(o){let a=n.get(o);return a===void 0&&(a={},n.set(o,a)),a}function i(o){n.delete(o)}function s(o,a,l){n.get(o)[a]=l}function r(){n=new WeakMap}return{has:t,get:e,remove:i,update:s,dispose:r}}function Ux(n,t){return n.groupOrder!==t.groupOrder?n.groupOrder-t.groupOrder:n.renderOrder!==t.renderOrder?n.renderOrder-t.renderOrder:n.material.id!==t.material.id?n.material.id-t.material.id:n.materialVariant!==t.materialVariant?n.materialVariant-t.materialVariant:n.z!==t.z?n.z-t.z:n.id-t.id}function If(n,t){return n.groupOrder!==t.groupOrder?n.groupOrder-t.groupOrder:n.renderOrder!==t.renderOrder?n.renderOrder-t.renderOrder:n.z!==t.z?t.z-n.z:n.id-t.id}function Lf(){let n=[],t=0,e=[],i=[],s=[];function r(){t=0,e.length=0,i.length=0,s.length=0}function o(d){let f=0;return d.isInstancedMesh&&(f+=2),d.isSkinnedMesh&&(f+=1),f}function a(d,f,p,_,m,g){let y=n[t];return y===void 0?(y={id:d.id,object:d,geometry:f,material:p,materialVariant:o(d),groupOrder:_,renderOrder:d.renderOrder,z:m,group:g},n[t]=y):(y.id=d.id,y.object=d,y.geometry=f,y.material=p,y.materialVariant=o(d),y.groupOrder=_,y.renderOrder=d.renderOrder,y.z=m,y.group=g),t++,y}function l(d,f,p,_,m,g,y){y.reversedDepth===!0&&(m=-m);let b=a(d,f,p,_,m,g);p.transmission>0?i.push(b):p.transparent===!0?s.push(b):e.push(b)}function c(d,f,p,_,m,g){let y=a(d,f,p,_,m,g);p.transmission>0?i.unshift(y):p.transparent===!0?s.unshift(y):e.unshift(y)}function h(d,f){e.length>1&&e.sort(d||Ux),i.length>1&&i.sort(f||If),s.length>1&&s.sort(f||If)}function u(){for(let d=t,f=n.length;d<f;d++){let p=n[d];if(p.id===null)break;p.id=null,p.object=null,p.geometry=null,p.material=null,p.group=null}}return{opaque:e,transmissive:i,transparent:s,init:r,push:l,unshift:c,finish:u,sort:h}}function Nx(){let n=new WeakMap;function t(i,s){let r=n.get(i),o;return r===void 0?(o=new Lf,n.set(i,[o])):s>=r.length?(o=new Lf,r.push(o)):o=r[s],o}function e(){n=new WeakMap}return{get:t,dispose:e}}function Fx(){let n={};return{get:function(t){if(n[t.id]!==void 0)return n[t.id];let e;switch(t.type){case"SunLight":case"DirectionalLight":e={direction:new D,color:new Gt};break;case"SpotLight":e={position:new D,direction:new D,color:new Gt,distance:0,coneCos:0,penumbraCos:0,decay:0};break;case"PointLight":e={position:new D,color:new Gt,distance:0,decay:0};break;case"HemisphereLight":e={direction:new D,skyColor:new Gt,groundColor:new Gt};break;case"RectAreaLight":e={color:new Gt,position:new D,halfWidth:new D,halfHeight:new D};break}return n[t.id]=e,e}}}function Ox(){let n={};return{get:function(t){if(n[t.id]!==void 0)return n[t.id];let e;switch(t.type){case"SunLight":case"DirectionalLight":e={shadowIntensity:1,shadowBias:0,shadowNormalBias:0,shadowRadius:1,shadowMapSize:new at};break;case"SpotLight":e={shadowIntensity:1,shadowBias:0,shadowNormalBias:0,shadowRadius:1,shadowMapSize:new at};break;case"PointLight":e={shadowIntensity:1,shadowBias:0,shadowNormalBias:0,shadowRadius:1,shadowMapSize:new at,shadowCameraNear:1,shadowCameraFar:1e3};break}return n[t.id]=e,e}}}var Bx=0;function zx(n,t){return(t.castShadow?2:0)-(n.castShadow?2:0)+(t.map?1:0)-(n.map?1:0)}function kx(n){let t=new Fx,e=Ox(),i={version:0,hash:{sunLength:-1,directionalLength:-1,pointLength:-1,spotLength:-1,rectAreaLength:-1,hemiLength:-1,numSunShadows:-1,numDirectionalShadows:-1,numPointShadows:-1,numSpotShadows:-1,numSpotMaps:-1,numLightProbes:-1},ambient:[0,0,0],probe:[],sun:[],sunShadow:[],sunShadowMap:[],sunShadowMatrix:[],sunShadowCascade:[],directional:[],directionalShadow:[],directionalShadowMap:[],directionalShadowMatrix:[],spot:[],spotLightMap:[],spotShadow:[],spotShadowMap:[],spotLightMatrix:[],rectArea:[],rectAreaLTC1:null,rectAreaLTC2:null,point:[],pointShadow:[],pointShadowMap:[],pointShadowMatrix:[],hemi:[],numSpotLightShadowsWithMaps:0,numLightProbes:0};for(let c=0;c<9;c++)i.probe.push(new D);let s=new D,r=new pe,o=new pe;function a(c){let h=0,u=0,d=0;for(let U=0;U<9;U++)i.probe[U].set(0,0,0);let f=0,p=0,_=0,m=0,g=0,y=0,b=0,x=0,S=0,E=0,C=0,v=0,w=0,A=0;c.sort(zx);for(let U=0,P=c.length;U<P;U++){let I=c[U],z=I.color,H=I.intensity,X=I.distance,rt=null;if(I.shadow&&I.shadow.map&&(I.shadow.map.texture.format===xs?rt=I.shadow.map.texture:rt=I.shadow.map.depthTexture||I.shadow.map.texture),I.isAmbientLight)h+=z.r*H,u+=z.g*H,d+=z.b*H;else if(I.isLightProbe){for(let J=0;J<9;J++)i.probe[J].addScaledVector(I.sh.coefficients[J],H);A++}else if(I.isSunLight){let J=t.get(I);if(J.color.copy(I.color).multiplyScalar(I.intensity),I.castShadow){let tt=I.shadow,et=e.get(I);et.shadowIntensity=tt.intensity,et.shadowBias=tt.bias,et.shadowNormalBias=tt.normalBias,et.shadowRadius=tt.radius,et.shadowMapSize.copy(tt.mapSize).multiply(tt.getFrameExtents()),i.sunShadow[p]=et,i.sunShadowMap[p]=rt;let Lt=tt.getViewportCount();for(let Ct=0;Ct<Lt;Ct++)i.sunShadowMatrix[_+Ct]=tt.getMatrix(Ct),i.sunShadowCascade[_+Ct]=tt._cascadeData[Ct];_+=Lt,p++}i.sun[f]=J,f++}else if(I.isDirectionalLight){let J=t.get(I);if(J.color.copy(I.color).multiplyScalar(I.intensity),I.castShadow){let tt=I.shadow,et=e.get(I);et.shadowIntensity=tt.intensity,et.shadowBias=tt.bias,et.shadowNormalBias=tt.normalBias,et.shadowRadius=tt.radius,et.shadowMapSize=tt.mapSize,i.directionalShadow[m]=et,i.directionalShadowMap[m]=rt,i.directionalShadowMatrix[m]=I.shadow.matrix,S++}i.directional[m]=J,m++}else if(I.isSpotLight){let J=t.get(I);J.position.setFromMatrixPosition(I.matrixWorld),J.color.copy(z).multiplyScalar(H),J.distance=X,J.coneCos=Math.cos(I.angle),J.penumbraCos=Math.cos(I.angle*(1-I.penumbra)),J.decay=I.decay,i.spot[y]=J;let tt=I.shadow;if(I.map&&(i.spotLightMap[v]=I.map,v++,tt.updateMatrices(I),I.castShadow&&w++),i.spotLightMatrix[y]=tt.matrix,I.castShadow){let et=e.get(I);et.shadowIntensity=tt.intensity,et.shadowBias=tt.bias,et.shadowNormalBias=tt.normalBias,et.shadowRadius=tt.radius,et.shadowMapSize=tt.mapSize,i.spotShadow[y]=et,i.spotShadowMap[y]=rt,C++}y++}else if(I.isRectAreaLight){let J=t.get(I);J.color.copy(z).multiplyScalar(H),J.halfWidth.set(I.width*.5,0,0),J.halfHeight.set(0,I.height*.5,0),i.rectArea[b]=J,b++}else if(I.isPointLight){let J=t.get(I);if(J.color.copy(I.color).multiplyScalar(I.intensity),J.distance=I.distance,J.decay=I.decay,I.castShadow){let tt=I.shadow,et=e.get(I);et.shadowIntensity=tt.intensity,et.shadowBias=tt.bias,et.shadowNormalBias=tt.normalBias,et.shadowRadius=tt.radius,et.shadowMapSize=tt.mapSize,et.shadowCameraNear=tt.camera.near,et.shadowCameraFar=tt.camera.far,i.pointShadow[g]=et,i.pointShadowMap[g]=rt,i.pointShadowMatrix[g]=I.shadow.matrix,E++}i.point[g]=J,g++}else if(I.isHemisphereLight){let J=t.get(I);J.skyColor.copy(I.color).multiplyScalar(H),J.groundColor.copy(I.groundColor).multiplyScalar(H),i.hemi[x]=J,x++}}b>0&&(n.has("OES_texture_float_linear")===!0?(i.rectAreaLTC1=Tt.LTC_FLOAT_1,i.rectAreaLTC2=Tt.LTC_FLOAT_2):(i.rectAreaLTC1=Tt.LTC_HALF_1,i.rectAreaLTC2=Tt.LTC_HALF_2)),i.ambient[0]=h,i.ambient[1]=u,i.ambient[2]=d;let L=i.hash;(L.sunLength!==f||L.directionalLength!==m||L.pointLength!==g||L.spotLength!==y||L.rectAreaLength!==b||L.hemiLength!==x||L.numSunShadows!==p||L.numDirectionalShadows!==S||L.numPointShadows!==E||L.numSpotShadows!==C||L.numSpotMaps!==v||L.numLightProbes!==A)&&(i.sun.length=f,i.directional.length=m,i.spot.length=y,i.rectArea.length=b,i.point.length=g,i.hemi.length=x,i.sunShadow.length=p,i.sunShadowMap.length=p,i.sunShadowMatrix.length=_,i.sunShadowCascade.length=_,i.directionalShadow.length=S,i.directionalShadowMap.length=S,i.directionalShadowMatrix.length=S,i.pointShadow.length=E,i.pointShadowMap.length=E,i.pointShadowMatrix.length=E,i.spotShadow.length=C,i.spotShadowMap.length=C,i.spotLightMatrix.length=C+v-w,i.spotLightMap.length=v,i.numSpotLightShadowsWithMaps=w,i.numLightProbes=A,L.sunLength=f,L.directionalLength=m,L.pointLength=g,L.spotLength=y,L.rectAreaLength=b,L.hemiLength=x,L.numSunShadows=p,L.numDirectionalShadows=S,L.numPointShadows=E,L.numSpotShadows=C,L.numSpotMaps=v,L.numLightProbes=A,i.version=Bx++)}function l(c,h){let u=0,d=0,f=0,p=0,_=0,m=0,g=h.matrixWorldInverse;for(let y=0,b=c.length;y<b;y++){let x=c[y];if(x.isSunLight){let S=i.sun[u];S.direction.setFromMatrixPosition(x.matrixWorld),S.direction.transformDirection(g),u++}else if(x.isDirectionalLight){let S=i.directional[d];S.direction.setFromMatrixPosition(x.matrixWorld),s.setFromMatrixPosition(x.target.matrixWorld),S.direction.sub(s),S.direction.transformDirection(g),d++}else if(x.isSpotLight){let S=i.spot[p];S.position.setFromMatrixPosition(x.matrixWorld),S.position.applyMatrix4(g),S.direction.setFromMatrixPosition(x.matrixWorld),s.setFromMatrixPosition(x.target.matrixWorld),S.direction.sub(s),S.direction.transformDirection(g),p++}else if(x.isRectAreaLight){let S=i.rectArea[_];S.position.setFromMatrixPosition(x.matrixWorld),S.position.applyMatrix4(g),o.identity(),r.copy(x.matrixWorld),r.premultiply(g),o.extractRotation(r),S.halfWidth.set(x.width*.5,0,0),S.halfHeight.set(0,x.height*.5,0),S.halfWidth.applyMatrix4(o),S.halfHeight.applyMatrix4(o),_++}else if(x.isPointLight){let S=i.point[f];S.position.setFromMatrixPosition(x.matrixWorld),S.position.applyMatrix4(g),f++}else if(x.isHemisphereLight){let S=i.hemi[m];S.direction.setFromMatrixPosition(x.matrixWorld),S.direction.transformDirection(g),m++}}}return{setup:a,setupView:l,state:i}}function Df(n){let t=new kx(n),e=[],i=[],s=[];function r(d){u.camera=d,e.length=0,i.length=0,s.length=0}function o(d){e.push(d)}function a(d){i.push(d)}function l(d){s.push(d)}function c(){t.setup(e)}function h(d){t.setupView(e,d)}let u={lightsArray:e,shadowsArray:i,lightProbeGridArray:s,camera:null,lights:t,transmissionRenderTarget:{},textureUnits:0};return{init:r,state:u,setupLights:c,setupLightsView:h,pushLight:o,pushShadow:a,pushLightProbeGrid:l}}function Hx(n){let t=new WeakMap;function e(s,r=0){let o=t.get(s),a;return o===void 0?(a=new Df(n),t.set(s,[a])):r>=o.length?(a=new Df(n),o.push(a)):a=o[r],a}function i(){t=new WeakMap}return{get:e,dispose:i}}var Vx=`void main() {
	gl_Position = vec4( position, 1.0 );
}`,Gx=`uniform sampler2D shadow_pass;
uniform vec2 resolution;
uniform float radius;
void main() {
	const float samples = float( VSM_SAMPLES );
	float mean = 0.0;
	float squared_mean = 0.0;
	float uvStride = samples <= 1.0 ? 0.0 : 2.0 / ( samples - 1.0 );
	float uvStart = samples <= 1.0 ? 0.0 : - 1.0;
	for ( float i = 0.0; i < samples; i ++ ) {
		float uvOffset = uvStart + i * uvStride;
		#ifdef HORIZONTAL_PASS
			vec2 distribution = texture2D( shadow_pass, ( gl_FragCoord.xy + vec2( uvOffset, 0.0 ) * radius ) / resolution ).rg;
			mean += distribution.x;
			squared_mean += distribution.y * distribution.y + distribution.x * distribution.x;
		#else
			float depth = texture2D( shadow_pass, ( gl_FragCoord.xy + vec2( 0.0, uvOffset ) * radius ) / resolution ).r;
			mean += depth;
			squared_mean += depth * depth;
		#endif
	}
	mean = mean / samples;
	squared_mean = squared_mean / samples;
	float std_dev = sqrt( max( 0.0, squared_mean - mean * mean ) );
	gl_FragColor = vec4( mean, std_dev, 0.0, 1.0 );
}`,Wx=[new D(1,0,0),new D(-1,0,0),new D(0,1,0),new D(0,-1,0),new D(0,0,1),new D(0,0,-1)],Xx=[new D(0,-1,0),new D(0,-1,0),new D(0,0,1),new D(0,0,-1),new D(0,-1,0),new D(0,-1,0)],Uf=new pe,Vo=new D,Gh=new D;function qx(n,t,e){let i=new Sr,s=new at,r=new at,o=new Be,a=new ja,l=new Qa,c={},h=e.maxTextureSize,u={[di]:Un,[Un]:di,[Ri]:Ri},d=new Dn({defines:{VSM_SAMPLES:8},uniforms:{shadow_pass:{value:null},resolution:{value:new at},radius:{value:4}},vertexShader:Vx,fragmentShader:Gx}),f=d.clone();f.defines.HORIZONTAL_PASS=1;let p=new Pe;p.setAttribute("position",new un(new Float32Array([-1,-1,.5,3,-1,.5,-1,3,.5]),3));let _=new Ht(p,d),m=this;this.enabled=!1,this.autoUpdate=!0,this.needsUpdate=!1,this.type=ms;let g=this.type;this.render=function(E,C,v){if(m.enabled===!1||m.autoUpdate===!1&&m.needsUpdate===!1||E.length===0)return;this.type===bd&&(Yt("WebGLShadowMap: PCFSoftShadowMap has been removed. Using PCFShadowMap instead."),this.type=ms);let w=n.getRenderTarget(),A=n.getActiveCubeFace(),L=n.getActiveMipmapLevel(),U=n.state;U.setBlending(Ci),U.buffers.depth.getReversed()===!0?U.buffers.color.setClear(0,0,0,0):U.buffers.color.setClear(1,1,1,1),U.buffers.depth.setTest(!0),U.setScissorTest(!1);let P=g!==this.type;P&&C.traverse(function(I){I.material&&(Array.isArray(I.material)?I.material.forEach(z=>z.needsUpdate=!0):I.material.needsUpdate=!0)});for(let I=0,z=E.length;I<z;I++){let H=E[I],X=H.shadow;if(X===void 0){Yt("WebGLShadowMap:",H,"has no shadow.");continue}if(X.autoUpdate===!1&&X.needsUpdate===!1)continue;s.copy(X.mapSize);let rt=X.getFrameExtents();s.multiply(rt),r.copy(X.mapSize),(s.x>h||s.y>h)&&(s.x>h&&(r.x=Math.floor(h/rt.x),s.x=r.x*rt.x,X.mapSize.x=r.x),s.y>h&&(r.y=Math.floor(h/rt.y),s.y=r.y*rt.y,X.mapSize.y=r.y));let J=n.state.buffers.depth.getReversed();if(X.camera._reversedDepth=J,X.map===null||P===!0){if(X.map!==null&&(X.map.depthTexture!==null&&(X.map.depthTexture.dispose(),X.map.depthTexture=null),X.map.dispose()),this.type===Ir){if(H.isPointLight){Yt("WebGLShadowMap: VSM shadow maps are not supported for PointLights. Use PCF or BasicShadowMap instead.");continue}X.map=new ln(s.x,s.y,{format:xs,type:pi,minFilter:tn,magFilter:tn,generateMipmaps:!1}),X.map.texture.name=H.name+".shadowMap",X.map.depthTexture=new Si(s.x,s.y,ti),X.map.depthTexture.name=H.name+".shadowMapDepth",X.map.depthTexture.format=Mi,X.map.depthTexture.compareFunction=null,X.map.depthTexture.minFilter=Ke,X.map.depthTexture.magFilter=Ke}else H.isPointLight?(X.map=new ic(s.x),X.map.depthTexture=new Wa(s.x,fi)):(X.map=new ln(s.x,s.y),X.map.depthTexture=new Si(s.x,s.y,fi)),X.map.depthTexture.name=H.name+".shadowMap",X.map.depthTexture.format=Mi,this.type===ms?(X.map.depthTexture.compareFunction=J?Ql:jl,X.map.depthTexture.minFilter=tn,X.map.depthTexture.magFilter=tn):(X.map.depthTexture.compareFunction=null,X.map.depthTexture.minFilter=Ke,X.map.depthTexture.magFilter=Ke);X.camera.updateProjectionMatrix()}X.map.isWebGLCubeRenderTarget!==!0&&(X.map.width!==s.x||X.map.height!==s.y)&&X.map.setSize(s.x,s.y);let tt=X.map.isWebGLCubeRenderTarget?6:X.getViewportCount();H.isPointLight!==!0&&X.updateMatrices(H,v);for(let et=0;et<tt;et++){let Lt=X.getCamera(et);if(H.isPointLight){let Ct=X.camera,se=X.matrix,ee=H.distance||Ct.far;ee!==Ct.far&&(Ct.far=ee,Ct.updateProjectionMatrix()),Vo.setFromMatrixPosition(H.matrixWorld),Ct.position.copy(Vo),Gh.copy(Ct.position),Gh.add(Wx[et]),Ct.up.copy(Xx[et]),Ct.lookAt(Gh),Ct.updateMatrixWorld(),se.makeTranslation(-Vo.x,-Vo.y,-Vo.z),Uf.multiplyMatrices(Ct.projectionMatrix,Ct.matrixWorldInverse),X._frustum.setFromProjectionMatrix(Uf,Ct.coordinateSystem,Ct.reversedDepth)}if(X.map.isWebGLCubeRenderTarget)n.setRenderTarget(X.map,et),n.clear();else{et===0&&(n.setRenderTarget(X.map),n.clear());let Ct=X.getViewport(et);o.set(r.x*Ct.x,r.y*Ct.y,r.x*Ct.z,r.y*Ct.w),U.viewport(o)}i=X.getFrustum(et),x(C,v,Lt,H,this.type)}X.isPointLightShadow!==!0&&this.type===Ir&&y(X,v),X.needsUpdate=!1}g=this.type,m.needsUpdate=!1,n.setRenderTarget(w,A,L)};function y(E,C){let v=t.update(_);d.defines.VSM_SAMPLES!==E.blurSamples&&(d.defines.VSM_SAMPLES=E.blurSamples,f.defines.VSM_SAMPLES=E.blurSamples,d.needsUpdate=!0,f.needsUpdate=!0),E.mapPass===null?E.mapPass=new ln(s.x,s.y,{format:xs,type:pi}):(E.mapPass.width!==E.map.width||E.mapPass.height!==E.map.height)&&E.mapPass.setSize(E.map.width,E.map.height),d.uniforms.shadow_pass.value=E.map.depthTexture,d.uniforms.resolution.value.set(E.map.width,E.map.height),d.uniforms.radius.value=E.radius,n.setRenderTarget(E.mapPass),n.clear(),n.renderBufferDirect(C,null,v,d,_,null),f.uniforms.shadow_pass.value=E.mapPass.texture,f.uniforms.resolution.value.set(E.map.width,E.map.height),f.uniforms.radius.value=E.radius,n.setRenderTarget(E.map),n.clear(),n.renderBufferDirect(C,null,v,f,_,null)}function b(E,C,v,w){let A=null,L=v.isPointLight===!0?E.customDistanceMaterial:E.customDepthMaterial;if(L!==void 0)A=L;else if(A=v.isPointLight===!0?l:a,n.localClippingEnabled&&C.clipShadows===!0&&Array.isArray(C.clippingPlanes)&&C.clippingPlanes.length!==0||C.displacementMap&&C.displacementScale!==0||C.alphaMap&&C.alphaTest>0||C.map&&C.alphaTest>0||C.alphaToCoverage===!0){let U=A.uuid,P=C.uuid,I=c[U];I===void 0&&(I={},c[U]=I);let z=I[P];z===void 0&&(z=A.clone(),I[P]=z,C.addEventListener("dispose",S)),A=z}if(A.visible=C.visible,A.wireframe=C.wireframe,w===Ir?A.side=C.shadowSide!==null?C.shadowSide:C.side:A.side=C.shadowSide!==null?C.shadowSide:u[C.side],A.alphaMap=C.alphaMap,A.alphaTest=C.alphaToCoverage===!0?.5:C.alphaTest,A.map=C.map,A.clipShadows=C.clipShadows,A.clippingPlanes=C.clippingPlanes,A.clipIntersection=C.clipIntersection,A.displacementMap=C.displacementMap,A.displacementScale=C.displacementScale,A.displacementBias=C.displacementBias,A.wireframeLinewidth=C.wireframeLinewidth,A.linewidth=C.linewidth,v.isPointLight===!0&&A.isMeshDistanceMaterial===!0){let U=n.properties.get(A);U.light=v}return A}function x(E,C,v,w,A){if(E.visible===!1)return;if(E.layers.test(C.layers)&&(E.isMesh||E.isLine||E.isPoints)&&(E.castShadow||E.receiveShadow&&A===Ir)&&(!E.frustumCulled||E.intersectsFrustum(i))){E.modelViewMatrix.multiplyMatrices(v.matrixWorldInverse,E.matrixWorld);let P=t.update(E),I=E.material;if(Array.isArray(I)){let z=P.groups;for(let H=0,X=z.length;H<X;H++){let rt=z[H],J=I[rt.materialIndex];if(J&&J.visible){let tt=b(E,J,w,A);E.onBeforeShadow(n,E,C,v,P,tt,rt),n.renderBufferDirect(v,null,P,tt,E,rt),E.onAfterShadow(n,E,C,v,P,tt,rt)}}}else if(I.visible){let z=b(E,I,w,A);E.onBeforeShadow(n,E,C,v,P,z,null),n.renderBufferDirect(v,null,P,z,E,null),E.onAfterShadow(n,E,C,v,P,z,null)}}let U=E.children;for(let P=0,I=U.length;P<I;P++)x(U[P],C,v,w,A)}function S(E){E.target.removeEventListener("dispose",S);for(let v in c){let w=c[v],A=E.target.uuid;A in w&&(w[A].dispose(),delete w[A])}}}function Yx(n,t){function e(){let F=!1,lt=new Be,O=null,_t=new Be(0,0,0,0);return{setMask:function(xt){O!==xt&&!F&&(n.colorMask(xt,xt,xt,xt),O=xt)},setLocked:function(xt){F=xt},setClear:function(xt,Y,pt,At,be){be===!0&&(xt*=At,Y*=At,pt*=At),lt.set(xt,Y,pt,At),_t.equals(lt)===!1&&(n.clearColor(xt,Y,pt,At),_t.copy(lt))},reset:function(){F=!1,O=null,_t.set(-1,0,0,0)}}}function i(){let F=!1,lt=!1,O=null,_t=null,xt=null;return{setReversed:function(Y){if(lt!==Y){let pt=t.get("EXT_clip_control");Y?pt.clipControlEXT(pt.LOWER_LEFT_EXT,pt.ZERO_TO_ONE_EXT):pt.clipControlEXT(pt.LOWER_LEFT_EXT,pt.NEGATIVE_ONE_TO_ONE_EXT),lt=Y;let At=xt;xt=null,this.setClear(At)}},getReversed:function(){return lt},setTest:function(Y){Y?nt(n.DEPTH_TEST):bt(n.DEPTH_TEST)},setMask:function(Y){O!==Y&&!F&&(n.depthMask(Y),O=Y)},setFunc:function(Y){if(lt&&(Y=rf[Y]),_t!==Y){switch(Y){case Ia:n.depthFunc(n.NEVER);break;case La:n.depthFunc(n.ALWAYS);break;case Da:n.depthFunc(n.LESS);break;case fr:n.depthFunc(n.LEQUAL);break;case Ua:n.depthFunc(n.EQUAL);break;case Na:n.depthFunc(n.GEQUAL);break;case Fa:n.depthFunc(n.GREATER);break;case Oa:n.depthFunc(n.NOTEQUAL);break;default:n.depthFunc(n.LEQUAL)}_t=Y}},setLocked:function(Y){F=Y},setClear:function(Y){xt!==Y&&(xt=Y,lt&&(Y=1-Y),n.clearDepth(Y))},reset:function(){F=!1,O=null,_t=null,xt=null,lt=!1}}}function s(){let F=!1,lt=null,O=null,_t=null,xt=null,Y=null,pt=null,At=null,be=null;return{setTest:function(ge){F||(ge?nt(n.STENCIL_TEST):bt(n.STENCIL_TEST))},setMask:function(ge){lt!==ge&&!F&&(n.stencilMask(ge),lt=ge)},setFunc:function(ge,_n,Pn){(O!==ge||_t!==_n||xt!==Pn)&&(n.stencilFunc(ge,_n,Pn),O=ge,_t=_n,xt=Pn)},setOp:function(ge,_n,Pn){(Y!==ge||pt!==_n||At!==Pn)&&(n.stencilOp(ge,_n,Pn),Y=ge,pt=_n,At=Pn)},setLocked:function(ge){F=ge},setClear:function(ge){be!==ge&&(n.clearStencil(ge),be=ge)},reset:function(){F=!1,lt=null,O=null,_t=null,xt=null,Y=null,pt=null,At=null,be=null}}}let r=new e,o=new i,a=new s,l=new WeakMap,c=new WeakMap,h={},u={},d={},f=new WeakMap,p=[],_=null,m=!1,g=null,y=null,b=null,x=null,S=null,E=null,C=null,v=new Gt(0,0,0),w=0,A=!1,L=null,U=null,P=null,I=null,z=null,H=n.getParameter(n.MAX_COMBINED_TEXTURE_IMAGE_UNITS),X=!1,rt=0,J=n.getParameter(n.VERSION);J.indexOf("WebGL")!==-1?(rt=parseFloat(/^WebGL (\d)/.exec(J)[1]),X=rt>=1):J.indexOf("OpenGL ES")!==-1&&(rt=parseFloat(/^OpenGL ES (\d)/.exec(J)[1]),X=rt>=2);let tt=null,et={},Lt=n.getParameter(n.SCISSOR_BOX),Ct=n.getParameter(n.VIEWPORT),se=new Be().fromArray(Lt),ee=new Be().fromArray(Ct);function re(F,lt,O,_t){let xt=new Uint8Array(4),Y=n.createTexture();n.bindTexture(F,Y),n.texParameteri(F,n.TEXTURE_MIN_FILTER,n.NEAREST),n.texParameteri(F,n.TEXTURE_MAG_FILTER,n.NEAREST);for(let pt=0;pt<O;pt++)F===n.TEXTURE_3D||F===n.TEXTURE_2D_ARRAY?n.texImage3D(lt,0,n.RGBA,1,1,_t,0,n.RGBA,n.UNSIGNED_BYTE,xt):n.texImage2D(lt+pt,0,n.RGBA,1,1,0,n.RGBA,n.UNSIGNED_BYTE,xt);return Y}let K={};K[n.TEXTURE_2D]=re(n.TEXTURE_2D,n.TEXTURE_2D,1),K[n.TEXTURE_CUBE_MAP]=re(n.TEXTURE_CUBE_MAP,n.TEXTURE_CUBE_MAP_POSITIVE_X,6),K[n.TEXTURE_2D_ARRAY]=re(n.TEXTURE_2D_ARRAY,n.TEXTURE_2D_ARRAY,1,1),K[n.TEXTURE_3D]=re(n.TEXTURE_3D,n.TEXTURE_3D,1,1),r.setClear(0,0,0,1),o.setClear(1),a.setClear(0),nt(n.DEPTH_TEST),o.setFunc(fr),ft(!1),yt(ch),nt(n.CULL_FACE),ct(Ci);function nt(F){h[F]!==!0&&(n.enable(F),h[F]=!0)}function bt(F){h[F]!==!1&&(n.disable(F),h[F]=!1)}function Xt(F,lt){return d[F]!==lt?(n.bindFramebuffer(F,lt),d[F]=lt,F===n.DRAW_FRAMEBUFFER&&(d[n.FRAMEBUFFER]=lt),F===n.FRAMEBUFFER&&(d[n.DRAW_FRAMEBUFFER]=lt),!0):!1}function St(F,lt){let O=p,_t=!1;if(F){O=f.get(lt),O===void 0&&(O=[],f.set(lt,O));let xt=F.textures;if(O.length!==xt.length||O[0]!==n.COLOR_ATTACHMENT0){for(let Y=0,pt=xt.length;Y<pt;Y++)O[Y]=n.COLOR_ATTACHMENT0+Y;O.length=xt.length,_t=!0}}else O[0]!==n.BACK&&(O[0]=n.BACK,_t=!0);_t&&n.drawBuffers(O)}function qt(F){return _!==F?(n.useProgram(F),_=F,!0):!1}let le={[Os]:n.FUNC_ADD,[Td]:n.FUNC_SUBTRACT,[wd]:n.FUNC_REVERSE_SUBTRACT};le[Ad]=n.MIN,le[Rd]=n.MAX;let it={[Cd]:n.ZERO,[Pd]:n.ONE,[Id]:n.SRC_COLOR,[fh]:n.SRC_ALPHA,[Od]:n.SRC_ALPHA_SATURATE,[Nd]:n.DST_COLOR,[Dd]:n.DST_ALPHA,[Ld]:n.ONE_MINUS_SRC_COLOR,[ph]:n.ONE_MINUS_SRC_ALPHA,[Fd]:n.ONE_MINUS_DST_COLOR,[Ud]:n.ONE_MINUS_DST_ALPHA,[Bd]:n.CONSTANT_COLOR,[zd]:n.ONE_MINUS_CONSTANT_COLOR,[kd]:n.CONSTANT_ALPHA,[Hd]:n.ONE_MINUS_CONSTANT_ALPHA};function ct(F,lt,O,_t,xt,Y,pt,At,be,ge){if(F===Ci){m===!0&&(bt(n.BLEND),m=!1);return}if(m===!1&&(nt(n.BLEND),m=!0),F!==Ed){if(F!==g||ge!==A){if((y!==Os||S!==Os)&&(n.blendEquation(n.FUNC_ADD),y=Os,S=Os),ge)switch(F){case Lr:n.blendFuncSeparate(n.ONE,n.ONE_MINUS_SRC_ALPHA,n.ONE,n.ONE_MINUS_SRC_ALPHA);break;case hh:n.blendFunc(n.ONE,n.ONE);break;case uh:n.blendFuncSeparate(n.ZERO,n.ONE_MINUS_SRC_COLOR,n.ZERO,n.ONE);break;case dh:n.blendFuncSeparate(n.DST_COLOR,n.ONE_MINUS_SRC_ALPHA,n.ZERO,n.ONE);break;default:Jt("WebGLState: Invalid blending: ",F);break}else switch(F){case Lr:n.blendFuncSeparate(n.SRC_ALPHA,n.ONE_MINUS_SRC_ALPHA,n.ONE,n.ONE_MINUS_SRC_ALPHA);break;case hh:n.blendFuncSeparate(n.SRC_ALPHA,n.ONE,n.ONE,n.ONE);break;case uh:Jt("WebGLState: SubtractiveBlending requires material.premultipliedAlpha = true");break;case dh:Jt("WebGLState: MultiplyBlending requires material.premultipliedAlpha = true");break;default:Jt("WebGLState: Invalid blending: ",F);break}b=null,x=null,E=null,C=null,v.set(0,0,0),w=0,g=F,A=ge}return}xt=xt||lt,Y=Y||O,pt=pt||_t,(lt!==y||xt!==S)&&(n.blendEquationSeparate(le[lt],le[xt]),y=lt,S=xt),(O!==b||_t!==x||Y!==E||pt!==C)&&(n.blendFuncSeparate(it[O],it[_t],it[Y],it[pt]),b=O,x=_t,E=Y,C=pt),(At.equals(v)===!1||be!==w)&&(n.blendColor(At.r,At.g,At.b,be),v.copy(At),w=be),g=F,A=!1}function dt(F,lt){F.side===Ri?bt(n.CULL_FACE):nt(n.CULL_FACE);let O=F.side===Un;lt&&(O=!O),ft(O),F.blending===Lr&&F.transparent===!1?ct(Ci):ct(F.blending,F.blendEquation,F.blendSrc,F.blendDst,F.blendEquationAlpha,F.blendSrcAlpha,F.blendDstAlpha,F.blendColor,F.blendAlpha,F.premultipliedAlpha),o.setFunc(F.depthFunc),o.setTest(F.depthTest),o.setMask(F.depthWrite),r.setMask(F.colorWrite);let _t=F.stencilWrite;a.setTest(_t),_t&&(a.setMask(F.stencilWriteMask),a.setFunc(F.stencilFunc,F.stencilRef,F.stencilFuncMask),a.setOp(F.stencilFail,F.stencilZFail,F.stencilZPass)),Vt(F.polygonOffset,F.polygonOffsetFactor,F.polygonOffsetUnits),F.alphaToCoverage===!0?nt(n.SAMPLE_ALPHA_TO_COVERAGE):bt(n.SAMPLE_ALPHA_TO_COVERAGE)}function ft(F){L!==F&&(F?n.frontFace(n.CW):n.frontFace(n.CCW),L=F)}function yt(F){F!==Md?(nt(n.CULL_FACE),F!==U&&(F===ch?n.cullFace(n.BACK):F===Sd?n.cullFace(n.FRONT):n.cullFace(n.FRONT_AND_BACK))):bt(n.CULL_FACE),U=F}function Bt(F){F!==P&&(X&&n.lineWidth(F),P=F)}function Vt(F,lt,O){F?(nt(n.POLYGON_OFFSET_FILL),(I!==lt||z!==O)&&(I=lt,z=O,o.getReversed()&&(lt=-lt),n.polygonOffset(lt,O))):bt(n.POLYGON_OFFSET_FILL)}function Zt(F){F?nt(n.SCISSOR_TEST):bt(n.SCISSOR_TEST)}function $t(F){F===void 0&&(F=n.TEXTURE0+H-1),tt!==F&&(n.activeTexture(F),tt=F)}function N(F,lt,O){O===void 0&&(tt===null?O=n.TEXTURE0+H-1:O=tt);let _t=et[O];_t===void 0&&(_t={type:void 0,texture:void 0},et[O]=_t),(_t.type!==F||_t.texture!==lt)&&(tt!==O&&(n.activeTexture(O),tt=O),n.bindTexture(F,lt||K[F]),_t.type=F,_t.texture=lt)}function _e(){let F=et[tt];F!==void 0&&F.type!==void 0&&(n.bindTexture(F.type,null),F.type=void 0,F.texture=void 0)}function ie(){try{n.compressedTexImage2D(...arguments)}catch(F){Jt("WebGLState:",F)}}function R(){try{n.compressedTexImage3D(...arguments)}catch(F){Jt("WebGLState:",F)}}function M(){try{n.texSubImage2D(...arguments)}catch(F){Jt("WebGLState:",F)}}function k(){try{n.texSubImage3D(...arguments)}catch(F){Jt("WebGLState:",F)}}function W(){try{n.compressedTexSubImage2D(...arguments)}catch(F){Jt("WebGLState:",F)}}function $(){try{n.compressedTexSubImage3D(...arguments)}catch(F){Jt("WebGLState:",F)}}function mt(){try{n.texStorage2D(...arguments)}catch(F){Jt("WebGLState:",F)}}function gt(){try{n.texStorage3D(...arguments)}catch(F){Jt("WebGLState:",F)}}function j(){try{n.texImage2D(...arguments)}catch(F){Jt("WebGLState:",F)}}function st(){try{n.texImage3D(...arguments)}catch(F){Jt("WebGLState:",F)}}function Mt(F){return u[F]!==void 0?u[F]:n.getParameter(F)}function zt(F,lt){u[F]!==lt&&(n.pixelStorei(F,lt),u[F]=lt)}function Et(F){se.equals(F)===!1&&(n.scissor(F.x,F.y,F.z,F.w),se.copy(F))}function q(F){ee.equals(F)===!1&&(n.viewport(F.x,F.y,F.z,F.w),ee.copy(F))}function ot(F,lt){let O=c.get(lt);O===void 0&&(O=new WeakMap,c.set(lt,O));let _t=O.get(F);_t===void 0&&(_t=n.getUniformBlockIndex(lt,F.name),O.set(F,_t))}function ut(F,lt){let _t=c.get(lt).get(F);l.get(lt)!==_t&&(n.uniformBlockBinding(lt,_t,F.__bindingPointIndex),l.set(lt,_t))}function Nt(){n.disable(n.BLEND),n.disable(n.CULL_FACE),n.disable(n.DEPTH_TEST),n.disable(n.POLYGON_OFFSET_FILL),n.disable(n.SCISSOR_TEST),n.disable(n.STENCIL_TEST),n.disable(n.SAMPLE_ALPHA_TO_COVERAGE),n.blendEquation(n.FUNC_ADD),n.blendFunc(n.ONE,n.ZERO),n.blendFuncSeparate(n.ONE,n.ZERO,n.ONE,n.ZERO),n.blendColor(0,0,0,0),n.colorMask(!0,!0,!0,!0),n.clearColor(0,0,0,0),n.depthMask(!0),n.depthFunc(n.LESS),o.setReversed(!1),n.clearDepth(1),n.stencilMask(4294967295),n.stencilFunc(n.ALWAYS,0,4294967295),n.stencilOp(n.KEEP,n.KEEP,n.KEEP),n.clearStencil(0),n.cullFace(n.BACK),n.frontFace(n.CCW),n.polygonOffset(0,0),n.activeTexture(n.TEXTURE0),n.bindFramebuffer(n.FRAMEBUFFER,null),n.bindFramebuffer(n.DRAW_FRAMEBUFFER,null),n.bindFramebuffer(n.READ_FRAMEBUFFER,null),n.useProgram(null),n.lineWidth(1),n.scissor(0,0,n.canvas.width,n.canvas.height),n.viewport(0,0,n.canvas.width,n.canvas.height),n.pixelStorei(n.PACK_ALIGNMENT,4),n.pixelStorei(n.UNPACK_ALIGNMENT,4),n.pixelStorei(n.UNPACK_FLIP_Y_WEBGL,!1),n.pixelStorei(n.UNPACK_PREMULTIPLY_ALPHA_WEBGL,!1),n.pixelStorei(n.UNPACK_COLORSPACE_CONVERSION_WEBGL,n.BROWSER_DEFAULT_WEBGL),n.pixelStorei(n.PACK_ROW_LENGTH,0),n.pixelStorei(n.PACK_SKIP_PIXELS,0),n.pixelStorei(n.PACK_SKIP_ROWS,0),n.pixelStorei(n.UNPACK_ROW_LENGTH,0),n.pixelStorei(n.UNPACK_IMAGE_HEIGHT,0),n.pixelStorei(n.UNPACK_SKIP_PIXELS,0),n.pixelStorei(n.UNPACK_SKIP_ROWS,0),n.pixelStorei(n.UNPACK_SKIP_IMAGES,0),h={},u={},tt=null,et={},d={},f=new WeakMap,p=[],_=null,m=!1,g=null,y=null,b=null,x=null,S=null,E=null,C=null,v=new Gt(0,0,0),w=0,A=!1,L=null,U=null,P=null,I=null,z=null,se.set(0,0,n.canvas.width,n.canvas.height),ee.set(0,0,n.canvas.width,n.canvas.height),r.reset(),o.reset(),a.reset()}return{buffers:{color:r,depth:o,stencil:a},enable:nt,disable:bt,bindFramebuffer:Xt,drawBuffers:St,useProgram:qt,setBlending:ct,setMaterial:dt,setFlipSided:ft,setCullFace:yt,setLineWidth:Bt,setPolygonOffset:Vt,setScissorTest:Zt,activeTexture:$t,bindTexture:N,unbindTexture:_e,compressedTexImage2D:ie,compressedTexImage3D:R,texImage2D:j,texImage3D:st,pixelStorei:zt,getParameter:Mt,updateUBOMapping:ot,uniformBlockBinding:ut,texStorage2D:mt,texStorage3D:gt,texSubImage2D:M,texSubImage3D:k,compressedTexSubImage2D:W,compressedTexSubImage3D:$,scissor:Et,viewport:q,reset:Nt}}function Zx(n,t,e,i,s,r,o){let a=t.has("WEBGL_multisampled_render_to_texture")?t.get("WEBGL_multisampled_render_to_texture"):null,l=typeof navigator>"u"?!1:/OculusBrowser/g.test(navigator.userAgent),c=new at,h=new WeakMap,u=new Set,d,f=new WeakMap,p=!1;try{p=typeof OffscreenCanvas<"u"&&new OffscreenCanvas(1,1).getContext("2d")!==null}catch{}function _(R,M){return p?new OffscreenCanvas(R,M):mr("canvas")}function m(R,M,k){let W=1,$=ie(R);if(($.width>k||$.height>k)&&(W=k/Math.max($.width,$.height)),W<1)if(typeof HTMLImageElement<"u"&&R instanceof HTMLImageElement||typeof HTMLCanvasElement<"u"&&R instanceof HTMLCanvasElement||typeof ImageBitmap<"u"&&R instanceof ImageBitmap||typeof VideoFrame<"u"&&R instanceof VideoFrame){let mt=Math.floor(W*$.width),gt=Math.floor(W*$.height);d===void 0&&(d=_(mt,gt));let j=M?_(mt,gt):d;return j.width=mt,j.height=gt,j.getContext("2d").drawImage(R,0,0,mt,gt),Yt("WebGLRenderer: Texture has been resized from ("+$.width+"x"+$.height+") to ("+mt+"x"+gt+")."),j}else return"data"in R&&Yt("WebGLRenderer: Image in DataTexture is too big ("+$.width+"x"+$.height+")."),R;return R}function g(R){return R.generateMipmaps}function y(R){n.generateMipmap(R)}function b(R){return R.isWebGLCubeRenderTarget?n.TEXTURE_CUBE_MAP:R.isWebGL3DRenderTarget?n.TEXTURE_3D:R.isWebGLArrayRenderTarget||R.isCompressedArrayTexture?n.TEXTURE_2D_ARRAY:n.TEXTURE_2D}function x(R,M,k,W,$,mt=!1){if(R!==null){if(n[R]!==void 0)return n[R];Yt("WebGLRenderer: Attempt to use non-existing WebGL internal format '"+R+"'")}let gt;W&&(gt=t.get("EXT_texture_norm16"),gt||Yt("WebGLRenderer: Unable to use normalized textures without EXT_texture_norm16 extension"));let j=M;if(M===n.RED&&(k===n.FLOAT&&(j=n.R32F),k===n.HALF_FLOAT&&(j=n.R16F),k===n.UNSIGNED_BYTE&&(j=n.R8),k===n.UNSIGNED_SHORT&&gt&&(j=gt.R16_EXT),k===n.SHORT&&gt&&(j=gt.R16_SNORM_EXT)),M===n.RED_INTEGER&&(k===n.UNSIGNED_BYTE&&(j=n.R8UI),k===n.UNSIGNED_SHORT&&(j=n.R16UI),k===n.UNSIGNED_INT&&(j=n.R32UI),k===n.BYTE&&(j=n.R8I),k===n.SHORT&&(j=n.R16I),k===n.INT&&(j=n.R32I)),M===n.RG&&(k===n.FLOAT&&(j=n.RG32F),k===n.HALF_FLOAT&&(j=n.RG16F),k===n.UNSIGNED_BYTE&&(j=n.RG8),k===n.UNSIGNED_SHORT&&gt&&(j=gt.RG16_EXT),k===n.SHORT&&gt&&(j=gt.RG16_SNORM_EXT)),M===n.RG_INTEGER&&(k===n.UNSIGNED_BYTE&&(j=n.RG8UI),k===n.UNSIGNED_SHORT&&(j=n.RG16UI),k===n.UNSIGNED_INT&&(j=n.RG32UI),k===n.BYTE&&(j=n.RG8I),k===n.SHORT&&(j=n.RG16I),k===n.INT&&(j=n.RG32I)),M===n.RGB_INTEGER&&(k===n.UNSIGNED_BYTE&&(j=n.RGB8UI),k===n.UNSIGNED_SHORT&&(j=n.RGB16UI),k===n.UNSIGNED_INT&&(j=n.RGB32UI),k===n.BYTE&&(j=n.RGB8I),k===n.SHORT&&(j=n.RGB16I),k===n.INT&&(j=n.RGB32I)),M===n.RGBA_INTEGER&&(k===n.UNSIGNED_BYTE&&(j=n.RGBA8UI),k===n.UNSIGNED_SHORT&&(j=n.RGBA16UI),k===n.UNSIGNED_INT&&(j=n.RGBA32UI),k===n.BYTE&&(j=n.RGBA8I),k===n.SHORT&&(j=n.RGBA16I),k===n.INT&&(j=n.RGBA32I)),M===n.RGB&&(k===n.UNSIGNED_SHORT&&gt&&(j=gt.RGB16_EXT),k===n.SHORT&&gt&&(j=gt.RGB16_SNORM_EXT),k===n.UNSIGNED_INT_5_9_9_9_REV&&(j=n.RGB9_E5),k===n.UNSIGNED_INT_10F_11F_11F_REV&&(j=n.R11F_G11F_B10F)),M===n.RGBA){let st=mt?oo:de.getTransfer($);k===n.FLOAT&&(j=n.RGBA32F),k===n.HALF_FLOAT&&(j=n.RGBA16F),k===n.UNSIGNED_BYTE&&(j=st===we?n.SRGB8_ALPHA8:n.RGBA8),k===n.UNSIGNED_SHORT&&gt&&(j=gt.RGBA16_EXT),k===n.SHORT&&gt&&(j=gt.RGBA16_SNORM_EXT),k===n.UNSIGNED_SHORT_4_4_4_4&&(j=n.RGBA4),k===n.UNSIGNED_SHORT_5_5_5_1&&(j=n.RGB5_A1)}return(j===n.R16F||j===n.R32F||j===n.RG16F||j===n.RG32F||j===n.RGBA16F||j===n.RGBA32F)&&t.get("EXT_color_buffer_float"),j}function S(R,M){let k;return R?M===null||M===fi||M===Ur?k=n.DEPTH24_STENCIL8:M===ti?k=n.DEPTH32F_STENCIL8:M===Dr&&(k=n.DEPTH24_STENCIL8,Yt("DepthTexture: 16 bit depth attachment is not supported with stencil. Using 24-bit attachment.")):M===null||M===fi||M===Ur?k=n.DEPTH_COMPONENT24:M===ti?k=n.DEPTH_COMPONENT32F:M===Dr&&(k=n.DEPTH_COMPONENT16),k}function E(R,M){return g(R)===!0||R.isFramebufferTexture&&R.minFilter!==Ke&&R.minFilter!==tn?Math.log2(Math.max(M.width,M.height))+1:R.mipmaps!==void 0&&R.mipmaps.length>0?R.mipmaps.length:R.isCompressedTexture&&Array.isArray(R.image)?M.mipmaps.length:1}function C(R){let M=R.target;M.removeEventListener("dispose",C),w(M),M.isVideoTexture&&h.delete(M),M.isHTMLTexture&&u.delete(M)}function v(R){let M=R.target;M.removeEventListener("dispose",v),L(M)}function w(R){let M=i.get(R);if(M.__webglInit===void 0)return;let k=R.source,W=f.get(k);if(W){let $=W[M.__cacheKey];$.usedTimes--,$.usedTimes===0&&A(R),Object.keys(W).length===0&&f.delete(k)}i.remove(R)}function A(R){let M=i.get(R);n.deleteTexture(M.__webglTexture);let k=R.source,W=f.get(k);delete W[M.__cacheKey],o.memory.textures--}function L(R){let M=i.get(R);if(R.depthTexture&&(R.depthTexture.dispose(),i.remove(R.depthTexture)),R.isWebGLCubeRenderTarget)for(let W=0;W<6;W++){if(Array.isArray(M.__webglFramebuffer[W]))for(let $=0;$<M.__webglFramebuffer[W].length;$++)n.deleteFramebuffer(M.__webglFramebuffer[W][$]);else n.deleteFramebuffer(M.__webglFramebuffer[W]);M.__webglDepthbuffer&&n.deleteRenderbuffer(M.__webglDepthbuffer[W])}else{if(Array.isArray(M.__webglFramebuffer))for(let W=0;W<M.__webglFramebuffer.length;W++)n.deleteFramebuffer(M.__webglFramebuffer[W]);else n.deleteFramebuffer(M.__webglFramebuffer);if(M.__webglDepthbuffer&&n.deleteRenderbuffer(M.__webglDepthbuffer),M.__webglMultisampledFramebuffer&&n.deleteFramebuffer(M.__webglMultisampledFramebuffer),M.__webglColorRenderbuffer)for(let W=0;W<M.__webglColorRenderbuffer.length;W++)M.__webglColorRenderbuffer[W]&&n.deleteRenderbuffer(M.__webglColorRenderbuffer[W]);M.__webglDepthRenderbuffer&&n.deleteRenderbuffer(M.__webglDepthRenderbuffer)}let k=R.textures;for(let W=0,$=k.length;W<$;W++){let mt=i.get(k[W]);mt.__webglTexture&&(n.deleteTexture(mt.__webglTexture),o.memory.textures--),i.remove(k[W])}i.remove(R)}let U=0;function P(){U=0}function I(){return U}function z(R){U=R}function H(){let R=U;return R>=s.maxTextures&&Yt("WebGLTextures: Trying to use "+(R+1)+" texture units while this GPU supports only "+s.maxTextures),U+=1,R}function X(R){let M=[];return M.push(R.wrapS),M.push(R.wrapT),M.push(R.wrapR||0),M.push(R.magFilter),M.push(R.minFilter),M.push(R.anisotropy),M.push(R.internalFormat),M.push(R.format),M.push(R.type),M.push(R.generateMipmaps),M.push(R.premultiplyAlpha),M.push(R.flipY),M.push(R.unpackAlignment),M.push(R.colorSpace),M.join()}function rt(R,M){let k=i.get(R);if(R.isVideoTexture&&N(R),R.isRenderTargetTexture===!1&&R.isExternalTexture!==!0&&R.version>0&&k.__version!==R.version){let W=R.image;if(W===null)Yt("WebGLRenderer: Texture marked for update but no image data found.");else if(W.complete===!1)Yt("WebGLRenderer: Texture marked for update but image is incomplete");else{bt(k,R,M);return}}else R.isExternalTexture&&(k.__webglTexture=R.sourceTexture?R.sourceTexture:null);e.bindTexture(n.TEXTURE_2D,k.__webglTexture,n.TEXTURE0+M)}function J(R,M){let k=i.get(R);if(R.isRenderTargetTexture===!1&&R.version>0&&k.__version!==R.version){bt(k,R,M);return}else R.isExternalTexture&&(k.__webglTexture=R.sourceTexture?R.sourceTexture:null);e.bindTexture(n.TEXTURE_2D_ARRAY,k.__webglTexture,n.TEXTURE0+M)}function tt(R,M){let k=i.get(R);if(R.isRenderTargetTexture===!1&&R.version>0&&k.__version!==R.version){bt(k,R,M);return}e.bindTexture(n.TEXTURE_3D,k.__webglTexture,n.TEXTURE0+M)}function et(R,M){let k=i.get(R);if(R.isCubeDepthTexture!==!0&&R.version>0&&k.__version!==R.version){Xt(k,R,M);return}e.bindTexture(n.TEXTURE_CUBE_MAP,k.__webglTexture,n.TEXTURE0+M)}let Lt={[Ba]:n.REPEAT,[yi]:n.CLAMP_TO_EDGE,[za]:n.MIRRORED_REPEAT},Ct={[Ke]:n.NEAREST,[Wd]:n.NEAREST_MIPMAP_NEAREST,[Lo]:n.NEAREST_MIPMAP_LINEAR,[tn]:n.LINEAR,[ml]:n.LINEAR_MIPMAP_NEAREST,[Pi]:n.LINEAR_MIPMAP_LINEAR},se={[Zd]:n.NEVER,[Qd]:n.ALWAYS,[Jd]:n.LESS,[jl]:n.LEQUAL,[$d]:n.EQUAL,[Ql]:n.GEQUAL,[Kd]:n.GREATER,[jd]:n.NOTEQUAL};function ee(R,M){if(M.type===ti&&t.has("OES_texture_float_linear")===!1&&(M.magFilter===tn||M.magFilter===ml||M.magFilter===Lo||M.magFilter===Pi||M.minFilter===tn||M.minFilter===ml||M.minFilter===Lo||M.minFilter===Pi)&&Yt("WebGLRenderer: Unable to use linear filtering with floating point textures. OES_texture_float_linear not supported on this device."),n.texParameteri(R,n.TEXTURE_WRAP_S,Lt[M.wrapS]),n.texParameteri(R,n.TEXTURE_WRAP_T,Lt[M.wrapT]),(R===n.TEXTURE_3D||R===n.TEXTURE_2D_ARRAY)&&n.texParameteri(R,n.TEXTURE_WRAP_R,Lt[M.wrapR]),n.texParameteri(R,n.TEXTURE_MAG_FILTER,Ct[M.magFilter]),n.texParameteri(R,n.TEXTURE_MIN_FILTER,Ct[M.minFilter]),M.compareFunction&&(n.texParameteri(R,n.TEXTURE_COMPARE_MODE,n.COMPARE_REF_TO_TEXTURE),n.texParameteri(R,n.TEXTURE_COMPARE_FUNC,se[M.compareFunction])),t.has("EXT_texture_filter_anisotropic")===!0){if(M.magFilter===Ke||M.minFilter!==Lo&&M.minFilter!==Pi||M.type===ti&&t.has("OES_texture_float_linear")===!1)return;if(M.anisotropy>1||i.get(M).__currentAnisotropy){let k=t.get("EXT_texture_filter_anisotropic");n.texParameterf(R,k.TEXTURE_MAX_ANISOTROPY_EXT,Math.min(M.anisotropy,s.getMaxAnisotropy())),i.get(M).__currentAnisotropy=M.anisotropy}}}function re(R,M){let k=!1;R.__webglInit===void 0&&(R.__webglInit=!0,M.addEventListener("dispose",C));let W=M.source,$=f.get(W);$===void 0&&($={},f.set(W,$));let mt=X(M);if(mt!==R.__cacheKey){$[mt]===void 0&&($[mt]={texture:n.createTexture(),usedTimes:0},o.memory.textures++,k=!0),$[mt].usedTimes++;let gt=$[R.__cacheKey];gt!==void 0&&($[R.__cacheKey].usedTimes--,gt.usedTimes===0&&A(M)),R.__cacheKey=mt,R.__webglTexture=$[mt].texture}return k}function K(R,M,k){return Math.floor(Math.floor(R/k)/M)}function nt(R,M,k,W){let mt=R.updateRanges;if(mt.length===0)e.texSubImage2D(n.TEXTURE_2D,0,0,0,M.width,M.height,k,W,M.data);else{mt.sort((zt,Et)=>zt.start-Et.start);let gt=0;for(let zt=1;zt<mt.length;zt++){let Et=mt[gt],q=mt[zt],ot=Et.start+Et.count,ut=K(q.start,M.width,4),Nt=K(Et.start,M.width,4);q.start<=ot+1&&ut===Nt&&K(q.start+q.count-1,M.width,4)===ut?Et.count=Math.max(Et.count,q.start+q.count-Et.start):(++gt,mt[gt]=q)}mt.length=gt+1;let j=e.getParameter(n.UNPACK_ROW_LENGTH),st=e.getParameter(n.UNPACK_SKIP_PIXELS),Mt=e.getParameter(n.UNPACK_SKIP_ROWS);e.pixelStorei(n.UNPACK_ROW_LENGTH,M.width);for(let zt=0,Et=mt.length;zt<Et;zt++){let q=mt[zt],ot=Math.floor(q.start/4),ut=Math.ceil(q.count/4),Nt=ot%M.width,F=Math.floor(ot/M.width),lt=ut,O=1;e.pixelStorei(n.UNPACK_SKIP_PIXELS,Nt),e.pixelStorei(n.UNPACK_SKIP_ROWS,F),e.texSubImage2D(n.TEXTURE_2D,0,Nt,F,lt,O,k,W,M.data)}R.clearUpdateRanges(),e.pixelStorei(n.UNPACK_ROW_LENGTH,j),e.pixelStorei(n.UNPACK_SKIP_PIXELS,st),e.pixelStorei(n.UNPACK_SKIP_ROWS,Mt)}}function bt(R,M,k){let W=n.TEXTURE_2D;(M.isDataArrayTexture||M.isCompressedArrayTexture)&&(W=n.TEXTURE_2D_ARRAY),M.isData3DTexture&&(W=n.TEXTURE_3D);let $=re(R,M),mt=M.source;e.bindTexture(W,R.__webglTexture,n.TEXTURE0+k);let gt=i.get(mt);if(mt.version!==gt.__version||$===!0){if(e.activeTexture(n.TEXTURE0+k),(typeof ImageBitmap<"u"&&M.image instanceof ImageBitmap)===!1){let O=de.getPrimaries(de.workingColorSpace),_t=M.colorSpace===Yi?null:de.getPrimaries(M.colorSpace),xt=M.colorSpace===Yi||O===_t?n.NONE:n.BROWSER_DEFAULT_WEBGL;e.pixelStorei(n.UNPACK_FLIP_Y_WEBGL,M.flipY),e.pixelStorei(n.UNPACK_PREMULTIPLY_ALPHA_WEBGL,M.premultiplyAlpha),e.pixelStorei(n.UNPACK_COLORSPACE_CONVERSION_WEBGL,xt)}e.pixelStorei(n.UNPACK_ALIGNMENT,M.unpackAlignment);let st=m(M.image,!1,s.maxTextureSize);st=_e(M,st);let Mt=r.convert(M.format,M.colorSpace),zt=r.convert(M.type),Et=x(M.internalFormat,Mt,zt,M.normalized,M.colorSpace,M.isVideoTexture);ee(W,M);let q,ot=M.mipmaps,ut=M.isVideoTexture!==!0,Nt=gt.__version===void 0||$===!0,F=mt.dataReady,lt=E(M,st);if(M.isDepthTexture)Et=S(M.format===_s,M.type),Nt&&(ut?e.texStorage2D(n.TEXTURE_2D,1,Et,st.width,st.height):e.texImage2D(n.TEXTURE_2D,0,Et,st.width,st.height,0,Mt,zt,null));else if(M.isDataTexture)if(ot.length>0){ut&&Nt&&e.texStorage2D(n.TEXTURE_2D,lt,Et,ot[0].width,ot[0].height);for(let O=0,_t=ot.length;O<_t;O++)q=ot[O],ut?F&&e.texSubImage2D(n.TEXTURE_2D,O,0,0,q.width,q.height,Mt,zt,q.data):e.texImage2D(n.TEXTURE_2D,O,Et,q.width,q.height,0,Mt,zt,q.data);M.generateMipmaps=!1}else ut?(Nt&&e.texStorage2D(n.TEXTURE_2D,lt,Et,st.width,st.height),F&&nt(M,st,Mt,zt)):e.texImage2D(n.TEXTURE_2D,0,Et,st.width,st.height,0,Mt,zt,st.data);else if(M.isCompressedTexture)if(M.isCompressedArrayTexture){ut&&Nt&&e.texStorage3D(n.TEXTURE_2D_ARRAY,lt,Et,ot[0].width,ot[0].height,st.depth);for(let O=0,_t=ot.length;O<_t;O++)if(q=ot[O],M.format!==ei)if(Mt!==null)if(ut){if(F)if(M.layerUpdates.size>0){let xt=Oh(q.width,q.height,M.format,M.type);for(let Y of M.layerUpdates){let pt=q.data.subarray(Y*xt/q.data.BYTES_PER_ELEMENT,(Y+1)*xt/q.data.BYTES_PER_ELEMENT);e.compressedTexSubImage3D(n.TEXTURE_2D_ARRAY,O,0,0,Y,q.width,q.height,1,Mt,pt)}}else e.compressedTexSubImage3D(n.TEXTURE_2D_ARRAY,O,0,0,0,q.width,q.height,st.depth,Mt,q.data)}else e.compressedTexImage3D(n.TEXTURE_2D_ARRAY,O,Et,q.width,q.height,st.depth,0,q.data,0,0);else Yt("WebGLRenderer: Attempt to load unsupported compressed texture format in .uploadTexture()");else ut?F&&e.texSubImage3D(n.TEXTURE_2D_ARRAY,O,0,0,0,q.width,q.height,st.depth,Mt,zt,q.data):e.texImage3D(n.TEXTURE_2D_ARRAY,O,Et,q.width,q.height,st.depth,0,Mt,zt,q.data);M.layerUpdates.size>0&&M.clearLayerUpdates()}else{ut&&Nt&&e.texStorage2D(n.TEXTURE_2D,lt,Et,ot[0].width,ot[0].height);for(let O=0,_t=ot.length;O<_t;O++)q=ot[O],M.format!==ei?Mt!==null?ut?F&&e.compressedTexSubImage2D(n.TEXTURE_2D,O,0,0,q.width,q.height,Mt,q.data):e.compressedTexImage2D(n.TEXTURE_2D,O,Et,q.width,q.height,0,q.data):Yt("WebGLRenderer: Attempt to load unsupported compressed texture format in .uploadTexture()"):ut?F&&e.texSubImage2D(n.TEXTURE_2D,O,0,0,q.width,q.height,Mt,zt,q.data):e.texImage2D(n.TEXTURE_2D,O,Et,q.width,q.height,0,Mt,zt,q.data)}else if(M.isDataArrayTexture)if(ut){if(Nt&&e.texStorage3D(n.TEXTURE_2D_ARRAY,lt,Et,st.width,st.height,st.depth),F)if(M.layerUpdates.size>0){let O=Oh(st.width,st.height,M.format,M.type);for(let _t of M.layerUpdates){let xt=st.data.subarray(_t*O/st.data.BYTES_PER_ELEMENT,(_t+1)*O/st.data.BYTES_PER_ELEMENT);e.texSubImage3D(n.TEXTURE_2D_ARRAY,0,0,0,_t,st.width,st.height,1,Mt,zt,xt)}M.clearLayerUpdates()}else e.texSubImage3D(n.TEXTURE_2D_ARRAY,0,0,0,0,st.width,st.height,st.depth,Mt,zt,st.data)}else e.texImage3D(n.TEXTURE_2D_ARRAY,0,Et,st.width,st.height,st.depth,0,Mt,zt,st.data);else if(M.isData3DTexture)ut?(Nt&&e.texStorage3D(n.TEXTURE_3D,lt,Et,st.width,st.height,st.depth),F&&e.texSubImage3D(n.TEXTURE_3D,0,0,0,0,st.width,st.height,st.depth,Mt,zt,st.data)):e.texImage3D(n.TEXTURE_3D,0,Et,st.width,st.height,st.depth,0,Mt,zt,st.data);else if(M.isFramebufferTexture){if(Nt)if(ut)e.texStorage2D(n.TEXTURE_2D,lt,Et,st.width,st.height);else{let O=st.width,_t=st.height;for(let xt=0;xt<lt;xt++)e.texImage2D(n.TEXTURE_2D,xt,Et,O,_t,0,Mt,zt,null),O>>=1,_t>>=1}}else if(M.isHTMLTexture){if("texElementImage2D"in n){let O=n.canvas;if(O.hasAttribute("layoutsubtree")||O.setAttribute("layoutsubtree","true"),st.parentNode!==O){O.appendChild(st),u.add(M),O.onpaint=_t=>{let xt=_t.changedElements;for(let Y of u)xt.includes(Y.image)&&(Y.needsUpdate=!0)},O.requestPaint();return}if(n.texElementImage2D.length===3)n.texElementImage2D(n.TEXTURE_2D,n.RGBA8,st);else{let xt=n.RGBA,Y=n.RGBA,pt=n.UNSIGNED_BYTE;n.texElementImage2D(n.TEXTURE_2D,0,xt,Y,pt,st)}n.texParameteri(n.TEXTURE_2D,n.TEXTURE_MIN_FILTER,n.LINEAR),n.texParameteri(n.TEXTURE_2D,n.TEXTURE_WRAP_S,n.CLAMP_TO_EDGE),n.texParameteri(n.TEXTURE_2D,n.TEXTURE_WRAP_T,n.CLAMP_TO_EDGE)}}else if(ot.length>0){if(ut&&Nt){let O=ie(ot[0]);e.texStorage2D(n.TEXTURE_2D,lt,Et,O.width,O.height)}for(let O=0,_t=ot.length;O<_t;O++)q=ot[O],ut?F&&e.texSubImage2D(n.TEXTURE_2D,O,0,0,Mt,zt,q):e.texImage2D(n.TEXTURE_2D,O,Et,Mt,zt,q);M.generateMipmaps=!1}else if(ut){if(Nt){let O=ie(st);e.texStorage2D(n.TEXTURE_2D,lt,Et,O.width,O.height)}F&&e.texSubImage2D(n.TEXTURE_2D,0,0,0,Mt,zt,st)}else e.texImage2D(n.TEXTURE_2D,0,Et,Mt,zt,st);g(M)&&y(W),gt.__version=mt.version,M.onUpdate&&M.onUpdate(M)}R.__version=M.version}function Xt(R,M,k){if(M.image.length!==6)return;let W=re(R,M),$=M.source;e.bindTexture(n.TEXTURE_CUBE_MAP,R.__webglTexture,n.TEXTURE0+k);let mt=i.get($);if($.version!==mt.__version||W===!0){e.activeTexture(n.TEXTURE0+k);let gt=de.getPrimaries(de.workingColorSpace),j=M.colorSpace===Yi?null:de.getPrimaries(M.colorSpace),st=M.colorSpace===Yi||gt===j?n.NONE:n.BROWSER_DEFAULT_WEBGL;e.pixelStorei(n.UNPACK_FLIP_Y_WEBGL,M.flipY),e.pixelStorei(n.UNPACK_PREMULTIPLY_ALPHA_WEBGL,M.premultiplyAlpha),e.pixelStorei(n.UNPACK_ALIGNMENT,M.unpackAlignment),e.pixelStorei(n.UNPACK_COLORSPACE_CONVERSION_WEBGL,st);let Mt=M.isCompressedTexture||M.image[0].isCompressedTexture,zt=M.image[0]&&M.image[0].isDataTexture,Et=[];for(let Y=0;Y<6;Y++)!Mt&&!zt?Et[Y]=m(M.image[Y],!0,s.maxCubemapSize):Et[Y]=zt?M.image[Y].image:M.image[Y],Et[Y]=_e(M,Et[Y]);let q=Et[0],ot=r.convert(M.format,M.colorSpace),ut=r.convert(M.type),Nt=x(M.internalFormat,ot,ut,M.normalized,M.colorSpace),F=M.isVideoTexture!==!0,lt=mt.__version===void 0||W===!0,O=$.dataReady,_t=E(M,q);ee(n.TEXTURE_CUBE_MAP,M);let xt;if(Mt){F&&lt&&e.texStorage2D(n.TEXTURE_CUBE_MAP,_t,Nt,q.width,q.height);for(let Y=0;Y<6;Y++){xt=Et[Y].mipmaps;for(let pt=0;pt<xt.length;pt++){let At=xt[pt];M.format!==ei?ot!==null?F?O&&e.compressedTexSubImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,pt,0,0,At.width,At.height,ot,At.data):e.compressedTexImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,pt,Nt,At.width,At.height,0,At.data):Yt("WebGLRenderer: Attempt to load unsupported compressed texture format in .setTextureCube()"):F?O&&e.texSubImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,pt,0,0,At.width,At.height,ot,ut,At.data):e.texImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,pt,Nt,At.width,At.height,0,ot,ut,At.data)}}}else{if(xt=M.mipmaps,F&&lt){xt.length>0&&_t++;let Y=ie(Et[0]);e.texStorage2D(n.TEXTURE_CUBE_MAP,_t,Nt,Y.width,Y.height)}for(let Y=0;Y<6;Y++)if(zt){F?O&&e.texSubImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,0,0,0,Et[Y].width,Et[Y].height,ot,ut,Et[Y].data):e.texImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,0,Nt,Et[Y].width,Et[Y].height,0,ot,ut,Et[Y].data);for(let pt=0;pt<xt.length;pt++){let be=xt[pt].image[Y].image;F?O&&e.texSubImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,pt+1,0,0,be.width,be.height,ot,ut,be.data):e.texImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,pt+1,Nt,be.width,be.height,0,ot,ut,be.data)}}else{F?O&&e.texSubImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,0,0,0,ot,ut,Et[Y]):e.texImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,0,Nt,ot,ut,Et[Y]);for(let pt=0;pt<xt.length;pt++){let At=xt[pt];F?O&&e.texSubImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,pt+1,0,0,ot,ut,At.image[Y]):e.texImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+Y,pt+1,Nt,ot,ut,At.image[Y])}}}g(M)&&y(n.TEXTURE_CUBE_MAP),mt.__version=$.version,M.onUpdate&&M.onUpdate(M)}R.__version=M.version}function St(R,M,k,W,$,mt){let gt=r.convert(k.format,k.colorSpace),j=r.convert(k.type),st=x(k.internalFormat,gt,j,k.normalized,k.colorSpace),Mt=i.get(M),zt=i.get(k);if(zt.__renderTarget=M,!Mt.__hasExternalTextures){let Et=Math.max(1,M.width>>mt),q=Math.max(1,M.height>>mt);$===n.TEXTURE_3D||$===n.TEXTURE_2D_ARRAY?e.texImage3D($,mt,st,Et,q,M.depth,0,gt,j,null):e.texImage2D($,mt,st,Et,q,0,gt,j,null)}e.bindFramebuffer(n.FRAMEBUFFER,R),$t(M)?a.framebufferTexture2DMultisampleEXT(n.FRAMEBUFFER,W,$,zt.__webglTexture,0,Zt(M)):($===n.TEXTURE_2D||$>=n.TEXTURE_CUBE_MAP_POSITIVE_X&&$<=n.TEXTURE_CUBE_MAP_NEGATIVE_Z)&&n.framebufferTexture2D(n.FRAMEBUFFER,W,$,zt.__webglTexture,mt),e.bindFramebuffer(n.FRAMEBUFFER,null)}function qt(R,M,k){if(n.bindRenderbuffer(n.RENDERBUFFER,R),M.depthBuffer){let W=M.depthTexture,$=W&&W.isDepthTexture?W.type:null,mt=S(M.stencilBuffer,$),gt=M.stencilBuffer?n.DEPTH_STENCIL_ATTACHMENT:n.DEPTH_ATTACHMENT;$t(M)?a.renderbufferStorageMultisampleEXT(n.RENDERBUFFER,Zt(M),mt,M.width,M.height):k?n.renderbufferStorageMultisample(n.RENDERBUFFER,Zt(M),mt,M.width,M.height):n.renderbufferStorage(n.RENDERBUFFER,mt,M.width,M.height),n.framebufferRenderbuffer(n.FRAMEBUFFER,gt,n.RENDERBUFFER,R)}else{let W=M.textures;for(let $=0;$<W.length;$++){let mt=W[$],gt=r.convert(mt.format,mt.colorSpace),j=r.convert(mt.type),st=x(mt.internalFormat,gt,j,mt.normalized,mt.colorSpace);$t(M)?a.renderbufferStorageMultisampleEXT(n.RENDERBUFFER,Zt(M),st,M.width,M.height):k?n.renderbufferStorageMultisample(n.RENDERBUFFER,Zt(M),st,M.width,M.height):n.renderbufferStorage(n.RENDERBUFFER,st,M.width,M.height)}}n.bindRenderbuffer(n.RENDERBUFFER,null)}function le(R,M,k){let W=M.isWebGLCubeRenderTarget===!0;if(e.bindFramebuffer(n.FRAMEBUFFER,R),!(M.depthTexture&&M.depthTexture.isDepthTexture))throw new Error("THREE.WebGLTextures: renderTarget.depthTexture must be an instance of THREE.DepthTexture.");let $=i.get(M.depthTexture);if($.__renderTarget=M,(!$.__webglTexture||M.depthTexture.image.width!==M.width||M.depthTexture.image.height!==M.height)&&(M.depthTexture.image.width=M.width,M.depthTexture.image.height=M.height,M.depthTexture.needsUpdate=!0),W){if($.__webglInit===void 0&&($.__webglInit=!0,M.depthTexture.addEventListener("dispose",C)),$.__webglTexture===void 0){$.__webglTexture=n.createTexture(),e.bindTexture(n.TEXTURE_CUBE_MAP,$.__webglTexture),ee(n.TEXTURE_CUBE_MAP,M.depthTexture);let Mt=r.convert(M.depthTexture.format),zt=r.convert(M.depthTexture.type),Et;M.depthTexture.format===Mi?Et=n.DEPTH_COMPONENT24:M.depthTexture.format===_s&&(Et=n.DEPTH24_STENCIL8);for(let q=0;q<6;q++)n.texImage2D(n.TEXTURE_CUBE_MAP_POSITIVE_X+q,0,Et,M.width,M.height,0,Mt,zt,null)}}else rt(M.depthTexture,0);let mt=$.__webglTexture,gt=Zt(M),j=W?n.TEXTURE_CUBE_MAP_POSITIVE_X+k:n.TEXTURE_2D,st=M.depthTexture.format===_s?n.DEPTH_STENCIL_ATTACHMENT:n.DEPTH_ATTACHMENT;if(M.depthTexture.format===Mi)$t(M)?a.framebufferTexture2DMultisampleEXT(n.FRAMEBUFFER,st,j,mt,0,gt):n.framebufferTexture2D(n.FRAMEBUFFER,st,j,mt,0);else if(M.depthTexture.format===_s)$t(M)?a.framebufferTexture2DMultisampleEXT(n.FRAMEBUFFER,st,j,mt,0,gt):n.framebufferTexture2D(n.FRAMEBUFFER,st,j,mt,0);else throw new Error("THREE.WebGLTextures: Unknown depthTexture format.")}function it(R){let M=i.get(R),k=R.isWebGLCubeRenderTarget===!0;if(M.__boundDepthTexture!==R.depthTexture){let W=R.depthTexture;if(M.__depthDisposeCallback&&M.__depthDisposeCallback(),W){let $=()=>{delete M.__boundDepthTexture,delete M.__depthDisposeCallback,W.removeEventListener("dispose",$)};W.addEventListener("dispose",$),M.__depthDisposeCallback=$}M.__boundDepthTexture=W}if(R.depthTexture&&!M.__autoAllocateDepthBuffer)if(k)for(let W=0;W<6;W++)le(M.__webglFramebuffer[W],R,W);else{let W=R.texture.mipmaps;W&&W.length>0?le(M.__webglFramebuffer[0],R,0):le(M.__webglFramebuffer,R,0)}else if(k){M.__webglDepthbuffer=[];for(let W=0;W<6;W++)if(e.bindFramebuffer(n.FRAMEBUFFER,M.__webglFramebuffer[W]),M.__webglDepthbuffer[W]===void 0)M.__webglDepthbuffer[W]=n.createRenderbuffer(),qt(M.__webglDepthbuffer[W],R,!1);else{let $=R.stencilBuffer?n.DEPTH_STENCIL_ATTACHMENT:n.DEPTH_ATTACHMENT,mt=M.__webglDepthbuffer[W];n.bindRenderbuffer(n.RENDERBUFFER,mt),n.framebufferRenderbuffer(n.FRAMEBUFFER,$,n.RENDERBUFFER,mt)}}else{let W=R.texture.mipmaps;if(W&&W.length>0?e.bindFramebuffer(n.FRAMEBUFFER,M.__webglFramebuffer[0]):e.bindFramebuffer(n.FRAMEBUFFER,M.__webglFramebuffer),M.__webglDepthbuffer===void 0)M.__webglDepthbuffer=n.createRenderbuffer(),qt(M.__webglDepthbuffer,R,!1);else{let $=R.stencilBuffer?n.DEPTH_STENCIL_ATTACHMENT:n.DEPTH_ATTACHMENT,mt=M.__webglDepthbuffer;n.bindRenderbuffer(n.RENDERBUFFER,mt),n.framebufferRenderbuffer(n.FRAMEBUFFER,$,n.RENDERBUFFER,mt)}}e.bindFramebuffer(n.FRAMEBUFFER,null)}function ct(R,M,k){let W=i.get(R);M!==void 0&&St(W.__webglFramebuffer,R,R.texture,n.COLOR_ATTACHMENT0,n.TEXTURE_2D,0),k!==void 0&&it(R)}function dt(R){let M=R.texture,k=i.get(R),W=i.get(M);R.addEventListener("dispose",v);let $=R.textures,mt=R.isWebGLCubeRenderTarget===!0,gt=$.length>1;if(gt||(W.__webglTexture===void 0&&(W.__webglTexture=n.createTexture()),W.__version=M.version,o.memory.textures++),mt){k.__webglFramebuffer=[];for(let j=0;j<6;j++)if(M.mipmaps&&M.mipmaps.length>0){k.__webglFramebuffer[j]=[];for(let st=0;st<M.mipmaps.length;st++)k.__webglFramebuffer[j][st]=n.createFramebuffer()}else k.__webglFramebuffer[j]=n.createFramebuffer()}else{if(M.mipmaps&&M.mipmaps.length>0){k.__webglFramebuffer=[];for(let j=0;j<M.mipmaps.length;j++)k.__webglFramebuffer[j]=n.createFramebuffer()}else k.__webglFramebuffer=n.createFramebuffer();if(gt)for(let j=0,st=$.length;j<st;j++){let Mt=i.get($[j]);Mt.__webglTexture===void 0&&(Mt.__webglTexture=n.createTexture(),o.memory.textures++)}if(R.samples>0&&$t(R)===!1){k.__webglMultisampledFramebuffer=n.createFramebuffer(),k.__webglColorRenderbuffer=[],e.bindFramebuffer(n.FRAMEBUFFER,k.__webglMultisampledFramebuffer);for(let j=0;j<$.length;j++){let st=$[j];k.__webglColorRenderbuffer[j]=n.createRenderbuffer(),n.bindRenderbuffer(n.RENDERBUFFER,k.__webglColorRenderbuffer[j]);let Mt=r.convert(st.format,st.colorSpace),zt=r.convert(st.type),Et=x(st.internalFormat,Mt,zt,st.normalized,st.colorSpace,R.isXRRenderTarget===!0),q=Zt(R);n.renderbufferStorageMultisample(n.RENDERBUFFER,q,Et,R.width,R.height),n.framebufferRenderbuffer(n.FRAMEBUFFER,n.COLOR_ATTACHMENT0+j,n.RENDERBUFFER,k.__webglColorRenderbuffer[j])}n.bindRenderbuffer(n.RENDERBUFFER,null),R.depthBuffer&&(k.__webglDepthRenderbuffer=n.createRenderbuffer(),qt(k.__webglDepthRenderbuffer,R,!0)),e.bindFramebuffer(n.FRAMEBUFFER,null)}}if(mt){e.bindTexture(n.TEXTURE_CUBE_MAP,W.__webglTexture),ee(n.TEXTURE_CUBE_MAP,M);for(let j=0;j<6;j++)if(M.mipmaps&&M.mipmaps.length>0)for(let st=0;st<M.mipmaps.length;st++)St(k.__webglFramebuffer[j][st],R,M,n.COLOR_ATTACHMENT0,n.TEXTURE_CUBE_MAP_POSITIVE_X+j,st);else St(k.__webglFramebuffer[j],R,M,n.COLOR_ATTACHMENT0,n.TEXTURE_CUBE_MAP_POSITIVE_X+j,0);g(M)&&y(n.TEXTURE_CUBE_MAP),e.unbindTexture()}else if(gt){for(let j=0,st=$.length;j<st;j++){let Mt=$[j],zt=i.get(Mt),Et=n.TEXTURE_2D;(R.isWebGL3DRenderTarget||R.isWebGLArrayRenderTarget)&&(Et=R.isWebGL3DRenderTarget?n.TEXTURE_3D:n.TEXTURE_2D_ARRAY),e.bindTexture(Et,zt.__webglTexture),ee(Et,Mt),St(k.__webglFramebuffer,R,Mt,n.COLOR_ATTACHMENT0+j,Et,0),g(Mt)&&y(Et)}e.unbindTexture()}else{let j=n.TEXTURE_2D;if((R.isWebGL3DRenderTarget||R.isWebGLArrayRenderTarget)&&(j=R.isWebGL3DRenderTarget?n.TEXTURE_3D:n.TEXTURE_2D_ARRAY),e.bindTexture(j,W.__webglTexture),ee(j,M),M.mipmaps&&M.mipmaps.length>0)for(let st=0;st<M.mipmaps.length;st++)St(k.__webglFramebuffer[st],R,M,n.COLOR_ATTACHMENT0,j,st);else St(k.__webglFramebuffer,R,M,n.COLOR_ATTACHMENT0,j,0);g(M)&&y(j),e.unbindTexture()}R.depthBuffer&&it(R)}function ft(R){let M=R.textures;for(let k=0,W=M.length;k<W;k++){let $=M[k];if(g($)){let mt=b(R),gt=i.get($).__webglTexture;e.bindTexture(mt,gt),y(mt),e.unbindTexture()}}}let yt=[],Bt=[];function Vt(R){if(R.samples>0){if($t(R)===!1){let M=R.textures,k=R.width,W=R.height,$=n.COLOR_BUFFER_BIT,mt=R.stencilBuffer?n.DEPTH_STENCIL_ATTACHMENT:n.DEPTH_ATTACHMENT,gt=i.get(R),j=M.length>1;if(j)for(let Mt=0;Mt<M.length;Mt++)e.bindFramebuffer(n.FRAMEBUFFER,gt.__webglMultisampledFramebuffer),n.framebufferRenderbuffer(n.FRAMEBUFFER,n.COLOR_ATTACHMENT0+Mt,n.RENDERBUFFER,null),e.bindFramebuffer(n.FRAMEBUFFER,gt.__webglFramebuffer),n.framebufferTexture2D(n.DRAW_FRAMEBUFFER,n.COLOR_ATTACHMENT0+Mt,n.TEXTURE_2D,null,0);e.bindFramebuffer(n.READ_FRAMEBUFFER,gt.__webglMultisampledFramebuffer);let st=R.texture.mipmaps;st&&st.length>0?e.bindFramebuffer(n.DRAW_FRAMEBUFFER,gt.__webglFramebuffer[0]):e.bindFramebuffer(n.DRAW_FRAMEBUFFER,gt.__webglFramebuffer);for(let Mt=0;Mt<M.length;Mt++){if(R.resolveDepthBuffer&&(R.depthBuffer&&($|=n.DEPTH_BUFFER_BIT),R.stencilBuffer&&R.resolveStencilBuffer&&($|=n.STENCIL_BUFFER_BIT)),j){n.framebufferRenderbuffer(n.READ_FRAMEBUFFER,n.COLOR_ATTACHMENT0,n.RENDERBUFFER,gt.__webglColorRenderbuffer[Mt]);let zt=i.get(M[Mt]).__webglTexture;n.framebufferTexture2D(n.DRAW_FRAMEBUFFER,n.COLOR_ATTACHMENT0,n.TEXTURE_2D,zt,0)}n.blitFramebuffer(0,0,k,W,0,0,k,W,$,n.NEAREST),l===!0&&(yt.length=0,Bt.length=0,yt.push(n.COLOR_ATTACHMENT0+Mt),R.depthBuffer&&R.storeMultisampledDepthBuffer===!1&&(yt.push(mt),Bt.push(mt),n.invalidateFramebuffer(n.DRAW_FRAMEBUFFER,Bt)),n.invalidateFramebuffer(n.READ_FRAMEBUFFER,yt))}if(e.bindFramebuffer(n.READ_FRAMEBUFFER,null),e.bindFramebuffer(n.DRAW_FRAMEBUFFER,null),j)for(let Mt=0;Mt<M.length;Mt++){e.bindFramebuffer(n.FRAMEBUFFER,gt.__webglMultisampledFramebuffer),n.framebufferRenderbuffer(n.FRAMEBUFFER,n.COLOR_ATTACHMENT0+Mt,n.RENDERBUFFER,gt.__webglColorRenderbuffer[Mt]);let zt=i.get(M[Mt]).__webglTexture;e.bindFramebuffer(n.FRAMEBUFFER,gt.__webglFramebuffer),n.framebufferTexture2D(n.DRAW_FRAMEBUFFER,n.COLOR_ATTACHMENT0+Mt,n.TEXTURE_2D,zt,0)}e.bindFramebuffer(n.DRAW_FRAMEBUFFER,gt.__webglMultisampledFramebuffer)}else if(R.depthBuffer&&R.storeMultisampledDepthBuffer===!1&&l){let M=R.stencilBuffer?n.DEPTH_STENCIL_ATTACHMENT:n.DEPTH_ATTACHMENT;n.invalidateFramebuffer(n.DRAW_FRAMEBUFFER,[M])}}}function Zt(R){return Math.min(s.maxSamples,R.samples)}function $t(R){let M=i.get(R);return R.samples>0&&t.has("WEBGL_multisampled_render_to_texture")===!0&&M.__useRenderToTexture!==!1}function N(R){let M=o.render.frame;h.get(R)!==M&&(h.set(R,M),R.update())}function _e(R,M){let k=R.colorSpace,W=R.format,$=R.type;return R.isCompressedTexture===!0||R.isVideoTexture===!0||k!==ro&&k!==Yi&&(de.getTransfer(k)===we?(W!==ei||$!==zn)&&Yt("WebGLTextures: sRGB encoded textures have to use RGBAFormat and UnsignedByteType."):Jt("WebGLTextures: Unsupported texture color space:",k)),M}function ie(R){return typeof HTMLImageElement<"u"&&R instanceof HTMLImageElement?(c.width=R.naturalWidth||R.width,c.height=R.naturalHeight||R.height):typeof VideoFrame<"u"&&R instanceof VideoFrame?(c.width=R.displayWidth,c.height=R.displayHeight):(c.width=R.width,c.height=R.height),c}this.allocateTextureUnit=H,this.resetTextureUnits=P,this.getTextureUnits=I,this.setTextureUnits=z,this.setTexture2D=rt,this.setTexture2DArray=J,this.setTexture3D=tt,this.setTextureCube=et,this.rebindTextures=ct,this.setupRenderTarget=dt,this.updateRenderTargetMipmap=ft,this.updateMultisampleRenderTarget=Vt,this.setupDepthRenderbuffer=it,this.setupFrameBufferTexture=St,this.useMultisampledRTT=$t,this.isReversedDepthBuffer=function(){return e.buffers.depth.getReversed()}}function Jx(n,t){function e(i,s=Yi){let r,o=de.getTransfer(s);if(i===zn)return n.UNSIGNED_BYTE;if(i===_l)return n.UNSIGNED_SHORT_4_4_4_4;if(i===xl)return n.UNSIGNED_SHORT_5_5_5_1;if(i===wh)return n.UNSIGNED_INT_5_9_9_9_REV;if(i===Ah)return n.UNSIGNED_INT_10F_11F_11F_REV;if(i===Eh)return n.BYTE;if(i===Th)return n.SHORT;if(i===Dr)return n.UNSIGNED_SHORT;if(i===gl)return n.INT;if(i===fi)return n.UNSIGNED_INT;if(i===ti)return n.FLOAT;if(i===pi)return n.HALF_FLOAT;if(i===Rh)return n.ALPHA;if(i===Ch)return n.RGB;if(i===ei)return n.RGBA;if(i===Mi)return n.DEPTH_COMPONENT;if(i===_s)return n.DEPTH_STENCIL;if(i===Nr)return n.RED;if(i===yl)return n.RED_INTEGER;if(i===xs)return n.RG;if(i===vl)return n.RG_INTEGER;if(i===Ml)return n.RGBA_INTEGER;if(i===Do||i===Uo||i===No||i===Fo)if(o===we)if(r=t.get("WEBGL_compressed_texture_s3tc_srgb"),r!==null){if(i===Do)return r.COMPRESSED_SRGB_S3TC_DXT1_EXT;if(i===Uo)return r.COMPRESSED_SRGB_ALPHA_S3TC_DXT1_EXT;if(i===No)return r.COMPRESSED_SRGB_ALPHA_S3TC_DXT3_EXT;if(i===Fo)return r.COMPRESSED_SRGB_ALPHA_S3TC_DXT5_EXT}else return null;else if(r=t.get("WEBGL_compressed_texture_s3tc"),r!==null){if(i===Do)return r.COMPRESSED_RGB_S3TC_DXT1_EXT;if(i===Uo)return r.COMPRESSED_RGBA_S3TC_DXT1_EXT;if(i===No)return r.COMPRESSED_RGBA_S3TC_DXT3_EXT;if(i===Fo)return r.COMPRESSED_RGBA_S3TC_DXT5_EXT}else return null;if(i===Sl||i===bl||i===El||i===Tl)if(r=t.get("WEBGL_compressed_texture_pvrtc"),r!==null){if(i===Sl)return r.COMPRESSED_RGB_PVRTC_4BPPV1_IMG;if(i===bl)return r.COMPRESSED_RGB_PVRTC_2BPPV1_IMG;if(i===El)return r.COMPRESSED_RGBA_PVRTC_4BPPV1_IMG;if(i===Tl)return r.COMPRESSED_RGBA_PVRTC_2BPPV1_IMG}else return null;if(i===wl||i===Al||i===Rl||i===Cl||i===Pl||i===Oo||i===Il)if(r=t.get("WEBGL_compressed_texture_etc"),r!==null){if(i===wl||i===Al)return o===we?r.COMPRESSED_SRGB8_ETC2:r.COMPRESSED_RGB8_ETC2;if(i===Rl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ETC2_EAC:r.COMPRESSED_RGBA8_ETC2_EAC;if(i===Cl)return r.COMPRESSED_R11_EAC;if(i===Pl)return r.COMPRESSED_SIGNED_R11_EAC;if(i===Oo)return r.COMPRESSED_RG11_EAC;if(i===Il)return r.COMPRESSED_SIGNED_RG11_EAC}else return null;if(i===Ll||i===Dl||i===Ul||i===Nl||i===Fl||i===Ol||i===Bl||i===zl||i===kl||i===Hl||i===Vl||i===Gl||i===Wl||i===Xl)if(r=t.get("WEBGL_compressed_texture_astc"),r!==null){if(i===Ll)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_4x4_KHR:r.COMPRESSED_RGBA_ASTC_4x4_KHR;if(i===Dl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_5x4_KHR:r.COMPRESSED_RGBA_ASTC_5x4_KHR;if(i===Ul)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_5x5_KHR:r.COMPRESSED_RGBA_ASTC_5x5_KHR;if(i===Nl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_6x5_KHR:r.COMPRESSED_RGBA_ASTC_6x5_KHR;if(i===Fl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_6x6_KHR:r.COMPRESSED_RGBA_ASTC_6x6_KHR;if(i===Ol)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_8x5_KHR:r.COMPRESSED_RGBA_ASTC_8x5_KHR;if(i===Bl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_8x6_KHR:r.COMPRESSED_RGBA_ASTC_8x6_KHR;if(i===zl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_8x8_KHR:r.COMPRESSED_RGBA_ASTC_8x8_KHR;if(i===kl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_10x5_KHR:r.COMPRESSED_RGBA_ASTC_10x5_KHR;if(i===Hl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_10x6_KHR:r.COMPRESSED_RGBA_ASTC_10x6_KHR;if(i===Vl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_10x8_KHR:r.COMPRESSED_RGBA_ASTC_10x8_KHR;if(i===Gl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_10x10_KHR:r.COMPRESSED_RGBA_ASTC_10x10_KHR;if(i===Wl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_12x10_KHR:r.COMPRESSED_RGBA_ASTC_12x10_KHR;if(i===Xl)return o===we?r.COMPRESSED_SRGB8_ALPHA8_ASTC_12x12_KHR:r.COMPRESSED_RGBA_ASTC_12x12_KHR}else return null;if(i===ql||i===Yl||i===Zl)if(r=t.get("EXT_texture_compression_bptc"),r!==null){if(i===ql)return o===we?r.COMPRESSED_SRGB_ALPHA_BPTC_UNORM_EXT:r.COMPRESSED_RGBA_BPTC_UNORM_EXT;if(i===Yl)return r.COMPRESSED_RGB_BPTC_SIGNED_FLOAT_EXT;if(i===Zl)return r.COMPRESSED_RGB_BPTC_UNSIGNED_FLOAT_EXT}else return null;if(i===Jl||i===$l||i===Bo||i===Kl)if(r=t.get("EXT_texture_compression_rgtc"),r!==null){if(i===Jl)return r.COMPRESSED_RED_RGTC1_EXT;if(i===$l)return r.COMPRESSED_SIGNED_RED_RGTC1_EXT;if(i===Bo)return r.COMPRESSED_RED_GREEN_RGTC2_EXT;if(i===Kl)return r.COMPRESSED_SIGNED_RED_GREEN_RGTC2_EXT}else return null;return i===Ur?n.UNSIGNED_INT_24_8:n[i]!==void 0?n[i]:null}return{convert:e}}var $x=`
void main() {

	gl_Position = vec4( position, 1.0 );

}`,Kx=`
uniform sampler2DArray depthColor;
uniform float depthWidth;
uniform float depthHeight;

void main() {

	vec2 coord = vec2( gl_FragCoord.x / depthWidth, gl_FragCoord.y / depthHeight );

	if ( coord.x >= 1.0 ) {

		gl_FragDepth = texture( depthColor, vec3( coord.x - 1.0, coord.y, 1 ) ).r;

	} else {

		gl_FragDepth = texture( depthColor, vec3( coord.x, coord.y, 0 ) ).r;

	}

}`,Kh=class{constructor(){this.texture=null,this.mesh=null,this.depthNear=0,this.depthFar=0}init(t,e){if(this.texture===null){let i=new po(t.texture);(t.depthNear!==e.depthNear||t.depthFar!==e.depthFar)&&(this.depthNear=t.depthNear,this.depthFar=t.depthFar),this.texture=i}}getMesh(t){if(this.texture!==null&&this.mesh===null){let e=t.cameras[0].viewport,i=new Dn({vertexShader:$x,fragmentShader:Kx,uniforms:{depthColor:{value:this.texture},depthWidth:{value:e.z},depthHeight:{value:e.w}}});this.mesh=new Ht(new hn(20,20),i)}return this.mesh}reset(){this.texture=null,this.mesh=null}getDepthTexture(){return this.texture}},jh=class extends hi{constructor(t,e){super();let i=this,s=null,r=1,o=null,a="local-floor",l=1,c=null,h=null,u=null,d=null,f=null,p=null,_=typeof XRWebGLBinding<"u",m=new Kh,g={},y=e.getContextAttributes(),b=null,x=null,S=[],E=[],C=new at,v=null,w=null,A=new an;A.viewport=new Be;let L=new an;L.viewport=new Be;let U=[A,L],P=new dl,I=null,z=null;this.cameraAutoUpdate=!0,this.enabled=!1,this.isPresenting=!1,this.getController=function(K){let nt=S[K];return nt===void 0&&(nt=new vr,S[K]=nt),nt.getTargetRaySpace()},this.getControllerGrip=function(K){let nt=S[K];return nt===void 0&&(nt=new vr,S[K]=nt),nt.getGripSpace()},this.getHand=function(K){let nt=S[K];return nt===void 0&&(nt=new vr,S[K]=nt),nt.getHandSpace()};function H(K){let nt=E.indexOf(K.inputSource);if(nt===-1)return;let bt=S[nt];bt!==void 0&&(bt.update(K.inputSource,K.frame,c||o),bt.dispatchEvent({type:K.type,data:K.inputSource}))}function X(){s.removeEventListener("select",H),s.removeEventListener("selectstart",H),s.removeEventListener("selectend",H),s.removeEventListener("squeeze",H),s.removeEventListener("squeezestart",H),s.removeEventListener("squeezeend",H),s.removeEventListener("end",X),s.removeEventListener("inputsourceschange",rt);for(let K=0;K<S.length;K++){let nt=E[K];nt!==null&&(E[K]=null,S[K].disconnect(nt))}I=null,z=null,m.reset();for(let K in g)delete g[K];if(t.setRenderTarget(b),f=null,d=null,u=null,s=null,x=null,re.stop(),i.isPresenting=!1,t.setPixelRatio(v),t.setSize(C.width,C.height,!1),w!==null){let K=w.camera;K.fov=w.fov,K.zoom=w.zoom,K.updateProjectionMatrix(),w=null}i.dispatchEvent({type:"sessionend"})}this.setFramebufferScaleFactor=function(K){r=K,i.isPresenting===!0&&Yt("WebXRManager: Cannot change framebuffer scale while presenting.")},this.setReferenceSpaceType=function(K){a=K,i.isPresenting===!0&&Yt("WebXRManager: Cannot change reference space type while presenting.")},this.getReferenceSpace=function(){return c||o},this.setReferenceSpace=function(K){c=K},this.getBaseLayer=function(){return d!==null?d:f},this.getBinding=function(){return u===null&&_&&(u=new XRWebGLBinding(s,e)),u},this.getFrame=function(){return p},this.getSession=function(){return s},this.setSession=async function(K){if(s=K,s!==null){if(b=t.getRenderTarget(),s.addEventListener("select",H),s.addEventListener("selectstart",H),s.addEventListener("selectend",H),s.addEventListener("squeeze",H),s.addEventListener("squeezestart",H),s.addEventListener("squeezeend",H),s.addEventListener("end",X),s.addEventListener("inputsourceschange",rt),y.xrCompatible!==!0&&await e.makeXRCompatible(),v=t.getPixelRatio(),t.getSize(C),_&&"createProjectionLayer"in XRWebGLBinding.prototype){let bt=null,Xt=null,St=null;y.depth&&(St=y.stencil?e.DEPTH24_STENCIL8:e.DEPTH_COMPONENT24,bt=y.stencil?_s:Mi,Xt=y.stencil?Ur:fi);let qt={colorFormat:e.RGBA8,depthFormat:St,scaleFactor:r};u=this.getBinding(),d=u.createProjectionLayer(qt),s.updateRenderState({layers:[d]}),t.setPixelRatio(1),t.setSize(d.textureWidth,d.textureHeight,!1),x=new ln(d.textureWidth,d.textureHeight,{format:ei,type:zn,depthTexture:new Si(d.textureWidth,d.textureHeight,Xt,void 0,void 0,void 0,void 0,void 0,void 0,bt),stencilBuffer:y.stencil,colorSpace:t.outputColorSpace,samples:y.antialias?4:0,resolveDepthBuffer:d.ignoreDepthValues===!1,resolveStencilBuffer:d.ignoreDepthValues===!1,storeMultisampledDepthBuffer:d.ignoreDepthValues===!1,storeMultisampledStencilBuffer:d.ignoreDepthValues===!1})}else{let bt={antialias:y.antialias,alpha:!0,depth:y.depth,stencil:y.stencil,framebufferScaleFactor:r};f=new XRWebGLLayer(s,e,bt),s.updateRenderState({baseLayer:f}),t.setPixelRatio(1),t.setSize(f.framebufferWidth,f.framebufferHeight,!1),x=new ln(f.framebufferWidth,f.framebufferHeight,{format:ei,type:zn,colorSpace:t.outputColorSpace,stencilBuffer:y.stencil,resolveDepthBuffer:f.ignoreDepthValues===!1,resolveStencilBuffer:f.ignoreDepthValues===!1,storeMultisampledDepthBuffer:f.ignoreDepthValues===!1,storeMultisampledStencilBuffer:f.ignoreDepthValues===!1})}x.isXRRenderTarget=!0,this.setFoveation(l),c=null,o=await s.requestReferenceSpace(a),re.setContext(s),re.start(),i.isPresenting=!0,i.dispatchEvent({type:"sessionstart"})}},this.getEnvironmentBlendMode=function(){if(s!==null)return s.environmentBlendMode},this.getDepthTexture=function(){return m.getDepthTexture()};function rt(K){for(let nt=0;nt<K.removed.length;nt++){let bt=K.removed[nt],Xt=E.indexOf(bt);Xt>=0&&(E[Xt]=null,S[Xt].disconnect(bt))}for(let nt=0;nt<K.added.length;nt++){let bt=K.added[nt],Xt=E.indexOf(bt);if(Xt===-1){for(let qt=0;qt<S.length;qt++)if(qt>=E.length){E.push(bt),Xt=qt;break}else if(E[qt]===null){E[qt]=bt,Xt=qt;break}if(Xt===-1)break}let St=S[Xt];St&&St.connect(bt)}}let J=new D,tt=new D;function et(K,nt,bt){J.setFromMatrixPosition(nt.matrixWorld),tt.setFromMatrixPosition(bt.matrixWorld);let Xt=J.distanceTo(tt),St=nt.projectionMatrix.elements,qt=bt.projectionMatrix.elements,le=St[14]/(St[10]-1),it=St[14]/(St[10]+1),ct=(St[9]+1)/St[5],dt=(St[9]-1)/St[5],ft=(St[8]-1)/St[0],yt=(qt[8]+1)/qt[0],Bt=le*ft,Vt=le*yt,Zt=Xt/(-ft+yt),$t=Zt*-ft;if(nt.matrixWorld.decompose(K.position,K.quaternion,K.scale),K.translateX($t),K.translateZ(Zt),K.matrixWorld.compose(K.position,K.quaternion,K.scale),K.matrixWorldInverse.copy(K.matrixWorld).invert(),St[10]===-1)K.projectionMatrix.copy(nt.projectionMatrix),K.projectionMatrixInverse.copy(nt.projectionMatrixInverse);else{let N=le+Zt,_e=it+Zt,ie=Bt-$t,R=Vt+(Xt-$t),M=ct*it/_e*N,k=dt*it/_e*N;K.projectionMatrix.makePerspective(ie,R,M,k,N,_e),K.projectionMatrixInverse.copy(K.projectionMatrix).invert()}}function Lt(K,nt){nt===null?K.matrixWorld.copy(K.matrix):K.matrixWorld.multiplyMatrices(nt.matrixWorld,K.matrix),K.matrixWorldInverse.copy(K.matrixWorld).invert()}this.updateCamera=function(K){if(s===null)return;let nt=K.near,bt=K.far;m.texture!==null&&(m.depthNear>0&&(nt=m.depthNear),m.depthFar>0&&(bt=m.depthFar)),P.near=L.near=A.near=nt,P.far=L.far=A.far=bt,(I!==P.near||z!==P.far)&&(s.updateRenderState({depthNear:P.near,depthFar:P.far}),I=P.near,z=P.far),P.layers.mask=K.layers.mask|6,A.layers.mask=P.layers.mask&-5,L.layers.mask=P.layers.mask&-3;let Xt=K.parent,St=P.cameras;Lt(P,Xt);for(let qt=0;qt<St.length;qt++)Lt(St[qt],Xt);St.length===2?et(P,A,L):P.projectionMatrix.copy(A.projectionMatrix),w===null&&K.isPerspectiveCamera&&(w={camera:K,fov:K.fov,zoom:K.zoom}),Ct(K,P,Xt)};function Ct(K,nt,bt){bt===null?K.matrix.copy(nt.matrixWorld):(K.matrix.copy(bt.matrixWorld),K.matrix.invert(),K.matrix.multiply(nt.matrixWorld)),K.matrix.decompose(K.position,K.quaternion,K.scale),K.updateMatrixWorld(!0),K.projectionMatrix.copy(nt.projectionMatrix),K.projectionMatrixInverse.copy(nt.projectionMatrixInverse),K.isPerspectiveCamera&&(K.fov=_r*2*Math.atan(1/K.projectionMatrix.elements[5]),K.zoom=1)}this.getCamera=function(){return P},this.getFoveation=function(){if(!(d===null&&f===null))return l},this.setFoveation=function(K){l=K,d!==null&&(d.fixedFoveation=K),f!==null&&f.fixedFoveation!==void 0&&(f.fixedFoveation=K)},this.hasDepthSensing=function(){return m.texture!==null},this.getDepthSensingMesh=function(){return m.getMesh(P)},this.getCameraTexture=function(K){return g[K]};let se=null;function ee(K,nt){if(h=nt.getViewerPose(c||o),p=nt,h!==null){let bt=h.views;f!==null&&(t.setRenderTargetFramebuffer(x,f.framebuffer),t.setRenderTarget(x));let Xt=!1;bt.length!==P.cameras.length&&(P.cameras.length=0,Xt=!0);for(let it=0;it<bt.length;it++){let ct=bt[it],dt=null;if(f!==null)dt=f.getViewport(ct);else{let yt=u.getViewSubImage(d,ct);dt=yt.viewport,it===0&&(t.setRenderTargetTextures(x,yt.colorTexture,yt.depthStencilTexture),t.setRenderTarget(x))}let ft=U[it];ft===void 0&&(ft=new an,ft.layers.enable(it),ft.viewport=new Be,U[it]=ft),ft.matrix.fromArray(ct.transform.matrix),ft.matrix.decompose(ft.position,ft.quaternion,ft.scale),ft.projectionMatrix.fromArray(ct.projectionMatrix),ft.projectionMatrixInverse.copy(ft.projectionMatrix).invert(),ft.viewport.set(dt.x,dt.y,dt.width,dt.height),it===0&&(P.matrix.copy(ft.matrix),P.matrix.decompose(P.position,P.quaternion,P.scale)),Xt===!0&&P.cameras.push(ft)}let St=s.enabledFeatures;if(St&&St.includes("depth-sensing")&&s.depthUsage=="gpu-optimized"&&_){u=i.getBinding();let it=u.getDepthInformation(bt[0]);it&&it.isValid&&it.texture&&m.init(it,s.renderState)}if(St&&St.includes("camera-access")&&_){t.state.unbindTexture(),u=i.getBinding();for(let it=0;it<bt.length;it++){let ct=bt[it].camera;if(ct){let dt=g[ct];dt||(dt=new po,g[ct]=dt);let ft=u.getCameraImage(ct);dt.sourceTexture=ft}}}}for(let bt=0;bt<S.length;bt++){let Xt=E[bt],St=S[bt];Xt!==null&&St!==void 0&&St.update(Xt,nt,c||o)}se&&se(K,nt),nt.detectedPlanes&&i.dispatchEvent({type:"planesdetected",data:nt}),p=null}let re=new Nf;re.setAnimationLoop(ee),this.setAnimationLoop=function(K){se=K},this.dispose=function(){}}},jx=new pe,Hf=new Qt;Hf.set(-1,0,0,0,1,0,0,0,1);function Qx(n,t){function e(m,g){m.matrixAutoUpdate===!0&&m.updateMatrix(),g.value.copy(m.matrix)}function i(m,g){g.color.getRGB(m.fogColor.value,Uh(n)),g.isFog?(m.fogNear.value=g.near,m.fogFar.value=g.far):g.isFogExp2&&(m.fogDensity.value=g.density)}function s(m,g,y,b,x){g.isNodeMaterial?g.uniformsNeedUpdate=!1:g.isMeshBasicMaterial?r(m,g):g.isMeshLambertMaterial?(r(m,g),g.envMap&&(m.envMapIntensity.value=g.envMapIntensity)):g.isMeshToonMaterial?(r(m,g),u(m,g)):g.isMeshPhongMaterial?(r(m,g),h(m,g),g.envMap&&(m.envMapIntensity.value=g.envMapIntensity)):g.isMeshStandardMaterial?(r(m,g),d(m,g),g.isMeshPhysicalMaterial&&f(m,g,x)):g.isMeshMatcapMaterial?(r(m,g),p(m,g)):g.isMeshDepthMaterial?r(m,g):g.isMeshDistanceMaterial?(r(m,g),_(m,g)):g.isMeshNormalMaterial?r(m,g):g.isLineBasicMaterial?(o(m,g),g.isLineDashedMaterial&&a(m,g)):g.isPointsMaterial?l(m,g,y,b):g.isSpriteMaterial?c(m,g):g.isShadowMaterial?(m.color.value.copy(g.color),m.opacity.value=g.opacity):g.isShaderMaterial&&(g.uniformsNeedUpdate=!1)}function r(m,g){m.opacity.value=g.opacity,g.color&&m.diffuse.value.copy(g.color),g.emissive&&m.emissive.value.copy(g.emissive).multiplyScalar(g.emissiveIntensity),g.map&&(m.map.value=g.map,e(g.map,m.mapTransform)),g.alphaMap&&(m.alphaMap.value=g.alphaMap,e(g.alphaMap,m.alphaMapTransform)),g.bumpMap&&(m.bumpMap.value=g.bumpMap,e(g.bumpMap,m.bumpMapTransform),m.bumpScale.value=g.bumpScale,g.side===Un&&(m.bumpScale.value*=-1)),g.normalMap&&(m.normalMap.value=g.normalMap,e(g.normalMap,m.normalMapTransform),m.normalScale.value.copy(g.normalScale),g.side===Un&&m.normalScale.value.negate()),g.displacementMap&&(m.displacementMap.value=g.displacementMap,e(g.displacementMap,m.displacementMapTransform),m.displacementScale.value=g.displacementScale,m.displacementBias.value=g.displacementBias),g.emissiveMap&&(m.emissiveMap.value=g.emissiveMap,e(g.emissiveMap,m.emissiveMapTransform)),g.specularMap&&(m.specularMap.value=g.specularMap,e(g.specularMap,m.specularMapTransform)),g.alphaTest>0&&(m.alphaTest.value=g.alphaTest);let y=t.get(g),b=y.envMap,x=y.envMapRotation;b&&(m.envMap.value=b,m.envMapRotation.value.setFromMatrix4(jx.makeRotationFromEuler(x)).transpose(),b.isCubeTexture&&b.isRenderTargetTexture===!1&&m.envMapRotation.value.premultiply(Hf),m.reflectivity.value=g.reflectivity,m.ior.value=g.ior,m.refractionRatio.value=g.refractionRatio),g.lightMap&&(m.lightMap.value=g.lightMap,m.lightMapIntensity.value=g.lightMapIntensity,e(g.lightMap,m.lightMapTransform)),g.aoMap&&(m.aoMap.value=g.aoMap,m.aoMapIntensity.value=g.aoMapIntensity,e(g.aoMap,m.aoMapTransform))}function o(m,g){m.diffuse.value.copy(g.color),m.opacity.value=g.opacity,g.map&&(m.map.value=g.map,e(g.map,m.mapTransform))}function a(m,g){m.dashSize.value=g.dashSize,m.totalSize.value=g.dashSize+g.gapSize,m.scale.value=g.scale}function l(m,g,y,b){m.diffuse.value.copy(g.color),m.opacity.value=g.opacity,m.size.value=g.size*y,m.scale.value=b*.5,g.map&&(m.map.value=g.map,e(g.map,m.uvTransform)),g.alphaMap&&(m.alphaMap.value=g.alphaMap,e(g.alphaMap,m.alphaMapTransform)),g.alphaTest>0&&(m.alphaTest.value=g.alphaTest)}function c(m,g){m.diffuse.value.copy(g.color),m.opacity.value=g.opacity,m.rotation.value=g.rotation,g.map&&(m.map.value=g.map,e(g.map,m.mapTransform)),g.alphaMap&&(m.alphaMap.value=g.alphaMap,e(g.alphaMap,m.alphaMapTransform)),g.alphaTest>0&&(m.alphaTest.value=g.alphaTest)}function h(m,g){m.specular.value.copy(g.specular),m.shininess.value=Math.max(g.shininess,1e-4)}function u(m,g){g.gradientMap&&(m.gradientMap.value=g.gradientMap)}function d(m,g){m.metalness.value=g.metalness,g.metalnessMap&&(m.metalnessMap.value=g.metalnessMap,e(g.metalnessMap,m.metalnessMapTransform)),m.roughness.value=g.roughness,g.roughnessMap&&(m.roughnessMap.value=g.roughnessMap,e(g.roughnessMap,m.roughnessMapTransform)),g.envMap&&(m.envMapIntensity.value=g.envMapIntensity)}function f(m,g,y){m.ior.value=g.ior,g.sheen>0&&(m.sheenColor.value.copy(g.sheenColor).multiplyScalar(g.sheen),m.sheenRoughness.value=g.sheenRoughness,g.sheenColorMap&&(m.sheenColorMap.value=g.sheenColorMap,e(g.sheenColorMap,m.sheenColorMapTransform)),g.sheenRoughnessMap&&(m.sheenRoughnessMap.value=g.sheenRoughnessMap,e(g.sheenRoughnessMap,m.sheenRoughnessMapTransform))),g.clearcoat>0&&(m.clearcoat.value=g.clearcoat,m.clearcoatRoughness.value=g.clearcoatRoughness,g.clearcoatMap&&(m.clearcoatMap.value=g.clearcoatMap,e(g.clearcoatMap,m.clearcoatMapTransform)),g.clearcoatRoughnessMap&&(m.clearcoatRoughnessMap.value=g.clearcoatRoughnessMap,e(g.clearcoatRoughnessMap,m.clearcoatRoughnessMapTransform)),g.clearcoatNormalMap&&(m.clearcoatNormalMap.value=g.clearcoatNormalMap,e(g.clearcoatNormalMap,m.clearcoatNormalMapTransform),m.clearcoatNormalScale.value.copy(g.clearcoatNormalScale),g.side===Un&&m.clearcoatNormalScale.value.negate())),g.dispersion>0&&(m.dispersion.value=g.dispersion),g.retroreflectivity>0&&(m.retroreflectivity.value=g.retroreflectivity),g.iridescence>0&&(m.iridescence.value=g.iridescence,m.iridescenceIOR.value=g.iridescenceIOR,m.iridescenceThicknessMinimum.value=g.iridescenceThicknessRange[0],m.iridescenceThicknessMaximum.value=g.iridescenceThicknessRange[1],g.iridescenceMap&&(m.iridescenceMap.value=g.iridescenceMap,e(g.iridescenceMap,m.iridescenceMapTransform)),g.iridescenceThicknessMap&&(m.iridescenceThicknessMap.value=g.iridescenceThicknessMap,e(g.iridescenceThicknessMap,m.iridescenceThicknessMapTransform))),g.transmission>0&&(m.transmission.value=g.transmission,m.transmissionSamplerMap.value=y.texture,m.transmissionSamplerSize.value.set(y.width,y.height),g.transmissionMap&&(m.transmissionMap.value=g.transmissionMap,e(g.transmissionMap,m.transmissionMapTransform)),m.thickness.value=g.thickness,g.thicknessMap&&(m.thicknessMap.value=g.thicknessMap,e(g.thicknessMap,m.thicknessMapTransform)),m.attenuationDistance.value=g.attenuationDistance,m.attenuationColor.value.copy(g.attenuationColor)),g.anisotropy>0&&(m.anisotropyVector.value.set(g.anisotropy*Math.cos(g.anisotropyRotation),g.anisotropy*Math.sin(g.anisotropyRotation)),g.anisotropyMap&&(m.anisotropyMap.value=g.anisotropyMap,e(g.anisotropyMap,m.anisotropyMapTransform))),m.specularIntensity.value=g.specularIntensity,m.specularColor.value.copy(g.specularColor),g.specularColorMap&&(m.specularColorMap.value=g.specularColorMap,e(g.specularColorMap,m.specularColorMapTransform)),g.specularIntensityMap&&(m.specularIntensityMap.value=g.specularIntensityMap,e(g.specularIntensityMap,m.specularIntensityMapTransform))}function p(m,g){g.matcap&&(m.matcap.value=g.matcap)}function _(m,g){let y=t.get(g).light;m.referencePosition.value.setFromMatrixPosition(y.matrixWorld),m.nearDistance.value=y.shadow.camera.near,m.farDistance.value=y.shadow.camera.far}return{refreshFogUniforms:i,refreshMaterialUniforms:s}}function ty(n,t,e,i){let s={},r={},o=[],a=n.getParameter(n.MAX_UNIFORM_BUFFER_BINDINGS);function l(x,S){let E=S.program;i.uniformBlockBinding(x,E)}function c(x,S){let E=s[x.id];E===void 0&&(m(x),E=h(x),s[x.id]=E,x.addEventListener("dispose",y));let C=S.program;i.updateUBOMapping(x,C);let v=t.render.frame;r[x.id]!==v&&(d(x),r[x.id]=v)}function h(x){let S=u();x.__bindingPointIndex=S;let E=n.createBuffer(),C=x.__size,v=x.usage;return n.bindBuffer(n.UNIFORM_BUFFER,E),n.bufferData(n.UNIFORM_BUFFER,C,v),n.bindBuffer(n.UNIFORM_BUFFER,null),n.bindBufferBase(n.UNIFORM_BUFFER,S,E),E}function u(){for(let x=0;x<a;x++)if(o.indexOf(x)===-1)return o.push(x),x;return Jt("WebGLRenderer: Maximum number of simultaneously usable uniforms groups reached."),0}function d(x){let S=s[x.id],E=x.uniforms,C=x.__cache;n.bindBuffer(n.UNIFORM_BUFFER,S);for(let v=0,w=E.length;v<w;v++){let A=E[v];if(Array.isArray(A))for(let L=0,U=A.length;L<U;L++)f(A[L],v,L,C);else f(A,v,0,C)}n.bindBuffer(n.UNIFORM_BUFFER,null)}function f(x,S,E,C){if(_(x,S,E,C)===!0){let v=x.__offset,w=x.value;if(Array.isArray(w)){let A=0;for(let L=0;L<w.length;L++){let U=w[L],P=g(U);p(U,x.__data,A),typeof U!="number"&&typeof U!="boolean"&&!U.isMatrix3&&!ArrayBuffer.isView(U)&&(A+=P.storage/Float32Array.BYTES_PER_ELEMENT)}}else p(w,x.__data,0);n.bufferSubData(n.UNIFORM_BUFFER,v,x.__data)}}function p(x,S,E){typeof x=="number"||typeof x=="boolean"?S[0]=x:x.isMatrix3?(S[0]=x.elements[0],S[1]=x.elements[1],S[2]=x.elements[2],S[3]=0,S[4]=x.elements[3],S[5]=x.elements[4],S[6]=x.elements[5],S[7]=0,S[8]=x.elements[6],S[9]=x.elements[7],S[10]=x.elements[8],S[11]=0):ArrayBuffer.isView(x)?S.set(new x.constructor(x.buffer,x.byteOffset,S.length)):x.toArray(S,E)}function _(x,S,E,C){let v=x.value,w=S+"_"+E;if(C[w]===void 0)return typeof v=="number"||typeof v=="boolean"?C[w]=v:ArrayBuffer.isView(v)?C[w]=v.slice():C[w]=v.clone(),!0;{let A=C[w];if(typeof v=="number"||typeof v=="boolean"){if(A!==v)return C[w]=v,!0}else{if(ArrayBuffer.isView(v))return!0;if(A.equals(v)===!1)return A.copy(v),!0}}return!1}function m(x){let S=x.uniforms,E=0,C=16;for(let w=0,A=S.length;w<A;w++){let L=Array.isArray(S[w])?S[w]:[S[w]];for(let U=0,P=L.length;U<P;U++){let I=L[U],z=Array.isArray(I.value)?I.value:[I.value];for(let H=0,X=z.length;H<X;H++){let rt=z[H],J=g(rt),tt=E%C,et=tt%J.boundary,Lt=tt+et;E+=et,Lt!==0&&C-Lt<J.storage&&(E+=C-Lt),I.__data=new Float32Array(J.storage/Float32Array.BYTES_PER_ELEMENT),I.__offset=E,E+=J.storage}}}let v=E%C;return v>0&&(E+=C-v),x.__size=E,x.__cache={},this}function g(x){let S={boundary:0,storage:0};return typeof x=="number"||typeof x=="boolean"?(S.boundary=4,S.storage=4):x.isVector2?(S.boundary=8,S.storage=8):x.isVector3||x.isColor?(S.boundary=16,S.storage=12):x.isVector4?(S.boundary=16,S.storage=16):x.isMatrix3?(S.boundary=48,S.storage=48):x.isMatrix4?(S.boundary=64,S.storage=64):x.isTexture?Yt("WebGLRenderer: Texture samplers can not be part of an uniforms group."):ArrayBuffer.isView(x)?(S.boundary=16,S.storage=x.byteLength):Yt("WebGLRenderer: Unsupported uniform value type.",x),S}function y(x){let S=x.target;S.removeEventListener("dispose",y);let E=o.indexOf(S.__bindingPointIndex);o.splice(E,1),n.deleteBuffer(s[S.id]),delete s[S.id],delete r[S.id]}function b(){for(let x in s)n.deleteBuffer(s[x]);o=[],s={},r={}}return{bind:l,update:c,dispose:b}}var ey=new Uint16Array([12469,15057,12620,14925,13266,14620,13807,14376,14323,13990,14545,13625,14713,13328,14840,12882,14931,12528,14996,12233,15039,11829,15066,11525,15080,11295,15085,10976,15082,10705,15073,10495,13880,14564,13898,14542,13977,14430,14158,14124,14393,13732,14556,13410,14702,12996,14814,12596,14891,12291,14937,11834,14957,11489,14958,11194,14943,10803,14921,10506,14893,10278,14858,9960,14484,14039,14487,14025,14499,13941,14524,13740,14574,13468,14654,13106,14743,12678,14818,12344,14867,11893,14889,11509,14893,11180,14881,10751,14852,10428,14812,10128,14765,9754,14712,9466,14764,13480,14764,13475,14766,13440,14766,13347,14769,13070,14786,12713,14816,12387,14844,11957,14860,11549,14868,11215,14855,10751,14825,10403,14782,10044,14729,9651,14666,9352,14599,9029,14967,12835,14966,12831,14963,12804,14954,12723,14936,12564,14917,12347,14900,11958,14886,11569,14878,11247,14859,10765,14828,10401,14784,10011,14727,9600,14660,9289,14586,8893,14508,8533,15111,12234,15110,12234,15104,12216,15092,12156,15067,12010,15028,11776,14981,11500,14942,11205,14902,10752,14861,10393,14812,9991,14752,9570,14682,9252,14603,8808,14519,8445,14431,8145,15209,11449,15208,11451,15202,11451,15190,11438,15163,11384,15117,11274,15055,10979,14994,10648,14932,10343,14871,9936,14803,9532,14729,9218,14645,8742,14556,8381,14461,8020,14365,7603,15273,10603,15272,10607,15267,10619,15256,10631,15231,10614,15182,10535,15118,10389,15042,10167,14963,9787,14883,9447,14800,9115,14710,8665,14615,8318,14514,7911,14411,7507,14279,7198,15314,9675,15313,9683,15309,9712,15298,9759,15277,9797,15229,9773,15166,9668,15084,9487,14995,9274,14898,8910,14800,8539,14697,8234,14590,7790,14479,7409,14367,7067,14178,6621,15337,8619,15337,8631,15333,8677,15325,8769,15305,8871,15264,8940,15202,8909,15119,8775,15022,8565,14916,8328,14804,8009,14688,7614,14569,7287,14448,6888,14321,6483,14088,6171,15350,7402,15350,7419,15347,7480,15340,7613,15322,7804,15287,7973,15229,8057,15148,8012,15046,7846,14933,7611,14810,7357,14682,7069,14552,6656,14421,6316,14251,5948,14007,5528,15356,5942,15356,5977,15353,6119,15348,6294,15332,6551,15302,6824,15249,7044,15171,7122,15070,7050,14949,6861,14818,6611,14679,6349,14538,6067,14398,5651,14189,5311,13935,4958,15359,4123,15359,4153,15356,4296,15353,4646,15338,5160,15311,5508,15263,5829,15188,6042,15088,6094,14966,6001,14826,5796,14678,5543,14527,5287,14377,4985,14133,4586,13869,4257,15360,1563,15360,1642,15358,2076,15354,2636,15341,3350,15317,4019,15273,4429,15203,4732,15105,4911,14981,4932,14836,4818,14679,4621,14517,4386,14359,4156,14083,3795,13808,3437,15360,122,15360,137,15358,285,15355,636,15344,1274,15322,2177,15281,2765,15215,3223,15120,3451,14995,3569,14846,3567,14681,3466,14511,3305,14344,3121,14037,2800,13753,2467,15360,0,15360,1,15359,21,15355,89,15346,253,15325,479,15287,796,15225,1148,15133,1492,15008,1749,14856,1882,14685,1886,14506,1783,14324,1608,13996,1398,13702,1183]),Ii=null;function ny(){return Ii===null&&(Ii=new Is(ey,16,16,xs,pi),Ii.name="DFG_LUT",Ii.minFilter=tn,Ii.magFilter=tn,Ii.wrapS=yi,Ii.wrapT=yi,Ii.generateMipmaps=!1,Ii.needsUpdate=!0),Ii}var sc=class{constructor(t={}){let{canvas:e=ef(),context:i=null,depth:s=!0,stencil:r=!1,alpha:o=!1,antialias:a=!1,premultipliedAlpha:l=!0,preserveDrawingBuffer:c=!1,powerPreference:h="default",failIfMajorPerformanceCaveat:u=!1,reversedDepthBuffer:d=!1,outputBufferType:f=zn}=t;this.isWebGLRenderer=!0;let p;if(i!==null){if(typeof WebGLRenderingContext<"u"&&i instanceof WebGLRenderingContext)throw new Error("THREE.WebGLRenderer: WebGL 1 is not supported since r163.");p=i.getContextAttributes().alpha}else p=o;let _=f,m=new Set([Ml,vl,yl]),g=new Set([zn,fi,Dr,Ur,_l,xl]),y=new Uint32Array(4),b=new Int32Array(4),x=new D,S=null,E=null,C=[],v=[],w=null;this.domElement=e,this.debug={checkShaderErrors:!0,diagnostics:{keywords:!1},onShaderError:null},this.autoClear=!0,this.autoClearColor=!0,this.autoClearDepth=!0,this.autoClearStencil=!0,this.sortObjects=!0,this.clippingPlanes=[],this.localClippingEnabled=!1,this.toneMapping=Yn,this.toneMappingExposure=1,this.transmissionResolutionScale=1;let A=this,L=!1,U=null,P=null,I=null,z=null;this._outputColorSpace=Te;let H=0,X=0,rt=null,J=-1,tt=null,et=new Be,Lt=new Be,Ct=null,se=new Gt(0),ee=0,re=e.width,K=e.height,nt=1,bt=null,Xt=null,St=new Be(0,0,re,K),qt=new Be(0,0,re,K),le=!1,it=new Sr,ct=!1,dt=!1,ft=new pe,yt=new D,Bt=new Be,Vt={background:null,fog:null,environment:null,overrideMaterial:null,isScene:!0},Zt=!1;function $t(){return rt===null?nt:1}let N=i;function _e(T,B){return e.getContext(T,B)}let ie,R,M,k,W,$,mt,gt,j,st,Mt,zt,Et,q,ot,ut,Nt,F,lt,O,_t,xt,Y;try{let T={alpha:!0,depth:s,stencil:r,antialias:a,premultipliedAlpha:l,preserveDrawingBuffer:c,powerPreference:h,failIfMajorPerformanceCaveat:u};if("setAttribute"in e&&e.setAttribute("data-engine",`three.js r${"186"}`),e.addEventListener("webglcontextlost",be,!1),e.addEventListener("webglcontextrestored",ge,!1),e.addEventListener("webglcontextcreationerror",_n,!1),N===null){let B="webgl2";if(N=_e(B,T),N===null)throw _e(B)?new Error("THREE.WebGLRenderer: Error creating WebGL context with your selected attributes."):new Error("THREE.WebGLRenderer: Error creating WebGL context.")}pt()}catch(T){throw e.removeEventListener("webglcontextlost",be,!1),e.removeEventListener("webglcontextrestored",ge,!1),e.removeEventListener("webglcontextcreationerror",_n,!1),Jt("WebGLRenderer: "+T.message),T}function pt(){ie=new c1(N),ie.init(),_t=new Jx(N,ie),R=new Q_(N,ie,t,_t),M=new Yx(N,ie),R.reversedDepthBuffer&&d&&M.buffers.depth.setReversed(!0),P=N.createFramebuffer(),I=N.createFramebuffer(),z=N.createFramebuffer(),k=new d1(N),W=new Dx,$=new Zx(N,ie,M,W,R,_t,k),mt=new l1(A),gt=new pm(N),xt=new K_(N,gt),j=new h1(N,gt,k,xt),st=new p1(N,j,gt,xt,k),F=new f1(N,R,$),ot=new t1(W),Mt=new Lx(A,mt,ie,R,xt,ot),zt=new Qx(A,W),Et=new Nx,q=new Hx(ie),Nt=new $_(A,mt,M,st,p,l),ut=new qx(A,st,R),Y=new ty(N,k,R,M),lt=new j_(N,ie,k),O=new u1(N,ie,k),k.programs=Mt.programs,A.capabilities=R,A.extensions=ie,A.properties=W,A.renderLists=Et,A.shadowMap=ut,A.state=M,A.info=k}_!==zn&&(w=new g1(_,e.width,e.height,a,s,r));let At=new jh(A,N);this.xr=At,this.getContext=function(){return N},this.getContextAttributes=function(){return N.getContextAttributes()},this.forceContextLoss=function(){let T=ie.get("WEBGL_lose_context");T&&T.loseContext()},this.forceContextRestore=function(){let T=ie.get("WEBGL_lose_context");T&&T.restoreContext()},this.getPixelRatio=function(){return nt},this.setPixelRatio=function(T){T!==void 0&&(nt=T,this.setSize(re,K,!1))},this.getSize=function(T){return T.set(re,K)},this.setSize=function(T,B,Z=!0){if(At.isPresenting){Yt("WebGLRenderer: Can't change size while VR device is presenting.");return}re=T,K=B,e.width=Math.floor(T*nt),e.height=Math.floor(B*nt),Z===!0&&(e.style.width=T+"px",e.style.height=B+"px"),w!==null&&w.setSize(e.width,e.height),this.setViewport(0,0,T,B)},this.getDrawingBufferSize=function(T){return T.set(re*nt,K*nt).floor()},this.setDrawingBufferSize=function(T,B,Z){re=T,K=B,nt=Z,e.width=Math.floor(T*Z),e.height=Math.floor(B*Z),this.setViewport(0,0,T,B)},this.setEffects=function(T){if(_===zn){Jt("WebGLRenderer: setEffects() requires outputBufferType set to HalfFloatType or FloatType.");return}if(T){for(let B=0;B<T.length;B++)if(T[B].isOutputPass===!0){Yt("WebGLRenderer: OutputPass is not needed in setEffects(). Tone mapping and color space conversion are applied automatically.");break}}w.setEffects(T||[])},this.getCurrentViewport=function(T){return T.copy(et)},this.getViewport=function(T){return T.copy(St)},this.setViewport=function(T,B,Z,V){T.isVector4?St.set(T.x,T.y,T.z,T.w):St.set(T,B,Z,V),M.viewport(et.copy(St).multiplyScalar(nt).round())},this.getScissor=function(T){return T.copy(qt)},this.setScissor=function(T,B,Z,V){T.isVector4?qt.set(T.x,T.y,T.z,T.w):qt.set(T,B,Z,V),M.scissor(Lt.copy(qt).multiplyScalar(nt).round())},this.getScissorTest=function(){return le},this.setScissorTest=function(T){M.setScissorTest(le=T)},this.setOpaqueSort=function(T){bt=T},this.setTransparentSort=function(T){Xt=T},this.getClearColor=function(T){return T.copy(Nt.getClearColor())},this.setClearColor=function(){Nt.setClearColor(...arguments)},this.getClearAlpha=function(){return Nt.getClearAlpha()},this.setClearAlpha=function(){Nt.setClearAlpha(...arguments)},this.clear=function(T=!0,B=!0,Z=!0){let V=0;if(T){let G=!1;if(rt!==null){let Rt=rt.texture.format;G=m.has(Rt)}if(G){let Rt=rt.texture.type,Ut=g.has(Rt),wt=Nt.getClearColor(),Ft=Nt.getClearAlpha(),kt=wt.r,oe=wt.g,ue=wt.b;Ut?(y[0]=kt,y[1]=oe,y[2]=ue,y[3]=Ft,N.clearBufferuiv(N.COLOR,0,y)):(b[0]=kt,b[1]=oe,b[2]=ue,b[3]=Ft,N.clearBufferiv(N.COLOR,0,b))}else V|=N.COLOR_BUFFER_BIT}B&&(V|=N.DEPTH_BUFFER_BIT,this.state.buffers.depth.setMask(!0)),Z&&(V|=N.STENCIL_BUFFER_BIT,this.state.buffers.stencil.setMask(4294967295)),V!==0&&N.clear(V)},this.clearColor=function(){this.clear(!0,!1,!1)},this.clearDepth=function(){this.clear(!1,!0,!1)},this.clearStencil=function(){this.clear(!1,!1,!0)},this.setNodesHandler=function(T){T.setRenderer(this),U=T},this.dispose=function(){e.removeEventListener("webglcontextlost",be,!1),e.removeEventListener("webglcontextrestored",ge,!1),e.removeEventListener("webglcontextcreationerror",_n,!1),Nt.dispose(),Et.dispose(),q.dispose(),W.dispose(),mt.dispose(),st.dispose(),xt.dispose(),Y.dispose(),Mt.dispose(),At.dispose(),At.removeEventListener("sessionstart",Iu),At.removeEventListener("sessionend",Lu),Ts.stop()};function be(T){T.preventDefault(),Ih("WebGLRenderer: Context Lost."),L=!0}function ge(){Ih("WebGLRenderer: Context Restored."),L=!1;let T=k.autoReset,B=ut.enabled,Z=ut.autoUpdate,V=ut.needsUpdate,G=ut.type;pt(),k.autoReset=T,ut.enabled=B,ut.autoUpdate=Z,ut.needsUpdate=V,ut.type=G}function _n(T){Jt("WebGLRenderer: A WebGL context could not be created. Reason: ",T.statusMessage)}function Pn(T){let B=T.target;B.removeEventListener("dispose",Pn),zi(B)}function zi(T){Lp(T),W.remove(T)}function Lp(T){let B=W.get(T).programs;B!==void 0&&(B.forEach(function(Z){Mt.releaseProgram(Z)}),T.isShaderMaterial&&Mt.releaseShaderCache(T))}this.renderBufferDirect=function(T,B,Z,V,G,Rt){B===null&&(B=Vt);let Ut=G.isMesh&&G.matrixWorld.determinantAffine()<0,wt=Np(T,B,Z,V,G);M.setMaterial(V,Ut);let Ft=Z.index,kt=1;if(V.wireframe===!0){if(Ft=j.getWireframeAttribute(Z),Ft===void 0)return;kt=2}let oe=Z.drawRange,ue=Z.attributes.position,Ot=oe.start*kt,Ee=(oe.start+oe.count)*kt;Rt!==null&&(Ot=Math.max(Ot,Rt.start*kt),Ee=Math.min(Ee,(Rt.start+Rt.count)*kt)),Ft!==null?(Ot=Math.max(Ot,0),Ee=Math.min(Ee,Ft.count)):ue!=null&&(Ot=Math.max(Ot,0),Ee=Math.min(Ee,ue.count));let Je=Ee-Ot;if(Je<0||Je===1/0)return;xt.setup(G,V,wt,Z,Ft);let Ne,Le=lt;if(Ft!==null&&(Ne=gt.get(Ft),Le=O,Le.setIndex(Ne)),G.isMesh)V.wireframe===!0?(M.setLineWidth(V.wireframeLinewidth*$t()),Le.setMode(N.LINES)):Le.setMode(N.TRIANGLES);else if(G.isLine){let xn=V.linewidth;xn===void 0&&(xn=1),M.setLineWidth(xn*$t()),G.isLineSegments?Le.setMode(N.LINES):G.isLineLoop?Le.setMode(N.LINE_LOOP):Le.setMode(N.LINE_STRIP)}else G.isPoints?Le.setMode(N.POINTS):G.isSprite&&Le.setMode(N.TRIANGLES);if(G.isBatchedMesh)if(ie.get("WEBGL_multi_draw"))Le.renderMultiDraw(G._multiDrawStarts,G._multiDrawCounts,G._multiDrawCount);else{let xn=G._multiDrawStarts,Dt=G._multiDrawCounts,In=G._multiDrawCount,xe=Ft?gt.get(Ft).bytesPerElement:1,Kn=W.get(V).currentProgram.getUniforms();for(let _i=0;_i<In;_i++)Kn.setValue(N,"_gl_DrawID",_i),Le.render(xn[_i]/xe,Dt[_i])}else if(G.isInstancedMesh)Le.renderInstances(Ot,Je,G.count);else if(Z.isInstancedBufferGeometry){let xn=Z._maxInstanceCount!==void 0?Z._maxInstanceCount:1/0,Dt=Math.min(Z.instanceCount,xn);Le.renderInstances(Ot,Je,Dt)}else Le.render(Ot,Je)};function Pu(T,B,Z,V){U!==null&&T.isNodeMaterial&&U.setObject(V,T),ct===!0&&ot.setState(T,Z,!1),T.transparent===!0&&T.side===Ri&&T.forceSinglePass===!1?(T.side=Un,T.needsUpdate=!0,ia(T,B,V),T.side=di,T.needsUpdate=!0,ia(T,B,V),T.side=Ri):ia(T,B,V)}this.compile=function(T,B,Z=null){Z===null&&(Z=T),U!==null&&U.renderStart(T,B,Z),E=q.get(Z),E.init(B),v.push(E),Z.traverseVisible(function(G){G.isLight&&G.layers.test(B.layers)&&(E.pushLight(G),G.castShadow&&E.pushShadow(G))}),T!==Z&&T.traverseVisible(function(G){G.isLight&&G.layers.test(B.layers)&&(E.pushLight(G),G.castShadow&&E.pushShadow(G))}),E.setupLights(),U!==null&&U.updateLights(E.state.lightsArray),dt=this.localClippingEnabled,ct=ot.init(this.clippingPlanes,dt),ct===!0&&ot.setGlobalState(this.clippingPlanes,B),U!==null&&ut.render(E.state.shadowsArray,Z,B);let V=new Set;return T.traverse(function(G){if(!(G.isMesh||G.isPoints||G.isLine||G.isSprite))return;let Rt=G.material;if(Rt)if(Array.isArray(Rt))for(let Ut=0;Ut<Rt.length;Ut++){let wt=Rt[Ut];Pu(wt,Z,B,G),V.add(wt)}else Pu(Rt,Z,B,G),V.add(Rt)}),E=v.pop(),U!==null&&U.renderEnd(),V},this.compileAsync=function(T,B,Z=null){let V=this.compile(T,B,Z);return new Promise(G=>{function Rt(){if(V.forEach(function(Ut){let Ft=W.get(Ut).currentProgram;(Ft===void 0||Ft.isReady())&&V.delete(Ut)}),V.size===0){G(T);return}setTimeout(Rt,10)}ie.get("KHR_parallel_shader_compile")!==null?Rt():setTimeout(Rt,10)})};let Tc=null;function Dp(T){Tc&&Tc(T)}function Iu(){Ts.stop()}function Lu(){Ts.start()}let Ts=new Nf;Ts.setAnimationLoop(Dp),typeof self<"u"&&Ts.setContext(self),this.setAnimationLoop=function(T){Tc=T,At.setAnimationLoop(T),T===null?Ts.stop():Ts.start()},At.addEventListener("sessionstart",Iu),At.addEventListener("sessionend",Lu),this.render=function(T,B){if(B!==void 0&&B.isCamera!==!0){Jt("WebGLRenderer.render: camera is not an instance of THREE.Camera.");return}if(L===!0)return;U!==null&&U.renderStart(T,B);let Z=At.enabled===!0&&At.isPresenting===!0,V=w!==null&&(rt===null||Z)&&w.begin(A,rt);if(T.matrixWorldAutoUpdate===!0&&T.updateMatrixWorld(),B.parent===null&&B.matrixWorldAutoUpdate===!0&&B.updateMatrixWorld(),At.enabled===!0&&At.isPresenting===!0&&(w===null||w.isCompositing()===!1)&&(At.cameraAutoUpdate===!0&&At.updateCamera(B),B=At.getCamera()),T.isScene===!0&&T.onBeforeRender(A,T,B,rt),E=q.get(T,v.length),E.init(B),E.state.textureUnits=$.getTextureUnits(),v.push(E),ft.multiplyMatrices(B.projectionMatrix,B.matrixWorldInverse),it.setFromProjectionMatrix(ft,ci,B.reversedDepth),dt=this.localClippingEnabled,ct=ot.init(this.clippingPlanes,dt),S=Et.get(T,C.length),S.init(),C.push(S),At.enabled===!0&&At.isPresenting===!0){let Ut=A.xr.getDepthSensingMesh();Ut!==null&&wc(Ut,B,-1/0,A.sortObjects)}wc(T,B,0,A.sortObjects),S.finish(),U!==null&&U.updateLights(E.state.lightsArray),A.sortObjects===!0&&S.sort(bt,Xt),Zt=At.enabled===!1||At.isPresenting===!1||At.hasDepthSensing()===!1,Zt&&Nt.addToRenderList(S,T),this.info.render.frame++,this.info.autoReset===!0&&this.info.reset(),ct===!0&&ot.beginShadows();let G=E.state.shadowsArray;if(ut.render(G,T,B),ct===!0&&ot.endShadows(),(V&&w.hasRenderPass())===!1){let Ut=S.opaque,wt=S.transmissive;if(E.setupLights(),B.isArrayCamera){let Ft=B.cameras;if(wt.length>0)for(let kt=0,oe=Ft.length;kt<oe;kt++){let ue=Ft[kt];Uu(Ut,wt,T,ue)}Zt&&Nt.render(T);for(let kt=0,oe=Ft.length;kt<oe;kt++){let ue=Ft[kt];Du(S,T,ue,ue.viewport)}}else wt.length>0&&Uu(Ut,wt,T,B),Zt&&Nt.render(T),Du(S,T,B)}rt!==null&&X===0&&($.updateMultisampleRenderTarget(rt),$.updateRenderTargetMipmap(rt)),V&&w.end(A),T.isScene===!0&&T.onAfterRender(A,T,B),xt.resetDefaultState(),J=-1,tt=null,v.pop(),v.length>0?(E=v[v.length-1],$.setTextureUnits(E.state.textureUnits),ct===!0&&ot.setGlobalState(A.clippingPlanes,E.state.camera)):E=null,C.pop(),C.length>0?S=C[C.length-1]:S=null,U!==null&&U.renderEnd()};function wc(T,B,Z,V){if(T.visible===!1)return;if(T.layers.test(B.layers)){if(T.isGroup)Z=T.renderOrder;else if(T.isLOD)T.autoUpdate===!0&&T.update(B);else if(T.isLightProbeGrid)E.pushLightProbeGrid(T);else if(T.isLight)E.pushLight(T),T.castShadow&&E.pushShadow(T);else if(T.isSprite){if(!T.frustumCulled||T.intersectsFrustum(it)){V&&Bt.setFromMatrixPosition(T.matrixWorld).applyMatrix4(ft);let Ut=st.update(T),wt=T.material;wt.visible&&S.push(T,Ut,wt,Z,Bt.z,null,B)}}else if((T.isMesh||T.isLine||T.isPoints)&&(!T.frustumCulled||T.intersectsFrustum(it))){let Ut=st.update(T),wt=T.material;if(V&&(T.boundingSphere!==void 0?(T.boundingSphere===null&&T.computeBoundingSphere(),Bt.copy(T.boundingSphere.center)):(Ut.boundingSphere===null&&Ut.computeBoundingSphere(),Bt.copy(Ut.boundingSphere.center)),Bt.applyMatrix4(T.matrixWorld).applyMatrix4(ft)),Array.isArray(wt)){let Ft=Ut.groups;for(let kt=0,oe=Ft.length;kt<oe;kt++){let ue=Ft[kt],Ot=wt[ue.materialIndex];Ot&&Ot.visible&&S.push(T,Ut,Ot,Z,Bt.z,ue,B)}}else wt.visible&&S.push(T,Ut,wt,Z,Bt.z,null,B)}}let Rt=T.children;for(let Ut=0,wt=Rt.length;Ut<wt;Ut++)wc(Rt[Ut],B,Z,V)}function Du(T,B,Z,V){let{opaque:G,transmissive:Rt,transparent:Ut}=T;E.setupLightsView(Z),ct===!0&&ot.setGlobalState(A.clippingPlanes,Z),V&&M.viewport(et.copy(V)),G.length>0&&na(G,B,Z),Rt.length>0&&na(Rt,B,Z),Ut.length>0&&na(Ut,B,Z),M.buffers.depth.setTest(!0),M.buffers.depth.setMask(!0),M.buffers.color.setMask(!0),M.setPolygonOffset(!1)}function Uu(T,B,Z,V){if((Z.isScene===!0?Z.overrideMaterial:null)!==null)return;if(E.state.transmissionRenderTarget[V.id]===void 0){let Ot=ie.has("EXT_color_buffer_half_float")||ie.has("EXT_color_buffer_float");E.state.transmissionRenderTarget[V.id]=new ln(1,1,{generateMipmaps:!0,type:Ot?pi:zn,minFilter:Pi,samples:Math.max(4,R.samples),stencilBuffer:r,resolveDepthBuffer:!1,resolveStencilBuffer:!1,storeMultisampledDepthBuffer:!1,storeMultisampledStencilBuffer:!1,colorSpace:de.workingColorSpace})}let Rt=E.state.transmissionRenderTarget[V.id],Ut=V.viewport||et;Rt.setSize(Ut.z*A.transmissionResolutionScale,Ut.w*A.transmissionResolutionScale);let wt=A.getRenderTarget(),Ft=A.getActiveCubeFace(),kt=A.getActiveMipmapLevel();A.setRenderTarget(Rt),A.getClearColor(se),ee=A.getClearAlpha(),ee<1&&A.setClearColor(16777215,.5),A.clear(),Zt&&Nt.render(Z);let oe=A.toneMapping;A.toneMapping=Yn;let ue=V.viewport;if(V.viewport!==void 0&&(V.viewport=void 0),E.setupLightsView(V),ct===!0&&ot.setGlobalState(A.clippingPlanes,V),na(T,Z,V),$.updateMultisampleRenderTarget(Rt),$.updateRenderTargetMipmap(Rt),ie.has("WEBGL_multisampled_render_to_texture")===!1){let Ot=!1;for(let Ee=0,Je=B.length;Ee<Je;Ee++){let Ne=B[Ee],{object:Le,geometry:xn,material:Dt,group:In}=Ne;if(Dt.side===Ri&&Le.layers.test(V.layers)){let xe=Dt.side;Dt.side=Un,Dt.needsUpdate=!0,Nu(Le,Z,V,xn,Dt,In),Dt.side=xe,Dt.needsUpdate=!0,Ot=!0}}Ot===!0&&($.updateMultisampleRenderTarget(Rt),$.updateRenderTargetMipmap(Rt))}A.setRenderTarget(wt,Ft,kt),A.setClearColor(se,ee),ue!==void 0&&(V.viewport=ue),A.toneMapping=oe}function na(T,B,Z){let V=B.isScene===!0?B.overrideMaterial:null;for(let G=0,Rt=T.length;G<Rt;G++){let Ut=T[G],{object:wt,geometry:Ft,group:kt}=Ut,oe=Ut.material;oe.allowOverride===!0&&V!==null&&(oe=V),wt.layers.test(Z.layers)&&Nu(wt,B,Z,Ft,oe,kt)}}function Nu(T,B,Z,V,G,Rt){U!==null&&G.isNodeMaterial&&U.setObject(T,G),T.onBeforeRender(A,B,Z,V,G,Rt),T.modelViewMatrix.multiplyMatrices(Z.matrixWorldInverse,T.matrixWorld),T.normalMatrix.getNormalMatrix(T.modelViewMatrix),G.onBeforeRender(A,B,Z,V,T,Rt),G.transparent===!0&&G.side===Ri&&G.forceSinglePass===!1?(G.side=Un,G.needsUpdate=!0,A.renderBufferDirect(Z,B,V,G,T,Rt),G.side=di,G.needsUpdate=!0,A.renderBufferDirect(Z,B,V,G,T,Rt),G.side=Ri):A.renderBufferDirect(Z,B,V,G,T,Rt),T.onAfterRender(A,B,Z,V,G,Rt)}function ia(T,B,Z){B.isScene!==!0&&(B=Vt);let V=W.get(T),G=E.state.lights,Rt=E.state.shadowsArray,Ut=G.state.version,wt=Mt.getParameters(T,G.state,Rt,B,Z,E.state.lightProbeGridArray),Ft=Mt.getProgramCacheKey(wt),kt=V.programs;V.environment=T.isMeshStandardMaterial||T.isMeshLambertMaterial||T.isMeshPhongMaterial?B.environment:null,V.fog=B.fog;let oe=T.isMeshStandardMaterial||T.isMeshLambertMaterial&&!T.envMap||T.isMeshPhongMaterial&&!T.envMap;V.envMap=mt.get(T.envMap||V.environment,oe),V.envMapRotation=V.environment!==null&&T.envMap===null?B.environmentRotation:T.envMapRotation,kt===void 0&&(T.addEventListener("dispose",Pn),kt=new Map,V.programs=kt);let ue=kt.get(Ft);if(ue!==void 0){if(V.currentProgram===ue&&V.lightsStateVersion===Ut)return Ou(T,wt),ue}else wt.uniforms=Mt.getUniforms(T),U!==null&&T.isNodeMaterial&&U.build(T,Z,wt),T.onBeforeCompile(wt,A),ue=Mt.acquireProgram(wt,Ft),kt.set(Ft,ue),V.uniforms=wt.uniforms;let Ot=V.uniforms;return(!T.isShaderMaterial&&!T.isRawShaderMaterial||T.clipping===!0)&&(Ot.clippingPlanes=ot.uniform),Ou(T,wt),V.needsLights=Op(T),V.lightsStateVersion=Ut,V.needsLights&&(Ot.ambientLightColor.value=G.state.ambient,Ot.lightProbe.value=G.state.probe,Ot.sunLights.value=G.state.sun,Ot.sunLightShadows.value=G.state.sunShadow,Ot.directionalLights.value=G.state.directional,Ot.directionalLightShadows.value=G.state.directionalShadow,Ot.spotLights.value=G.state.spot,Ot.spotLightShadows.value=G.state.spotShadow,Ot.rectAreaLights.value=G.state.rectArea,Ot.ltc_1.value=G.state.rectAreaLTC1,Ot.ltc_2.value=G.state.rectAreaLTC2,Ot.pointLights.value=G.state.point,Ot.pointLightShadows.value=G.state.pointShadow,Ot.hemisphereLights.value=G.state.hemi,Ot.sunShadowMatrix.value=G.state.sunShadowMatrix,Ot.sunShadowCascade.value=G.state.sunShadowCascade,Ot.directionalShadowMatrix.value=G.state.directionalShadowMatrix,Ot.spotLightMatrix.value=G.state.spotLightMatrix,Ot.spotLightMap.value=G.state.spotLightMap,Ot.pointShadowMatrix.value=G.state.pointShadowMatrix),V.lightProbeGrid=E.state.lightProbeGridArray.length>0,V.currentProgram=ue,V.uniformsList=null,ue}function Fu(T){if(T.uniformsList===null){let B=T.currentProgram.getUniforms();T.uniformsList=Br.seqWithValue(B.seq,T.uniforms)}return T.uniformsList}function Ou(T,B){let Z=W.get(T);Z.outputColorSpace=B.outputColorSpace,Z.batching=B.batching,Z.batchingColor=B.batchingColor,Z.instancing=B.instancing,Z.instancingColor=B.instancingColor,Z.instancingMorph=B.instancingMorph,Z.skinning=B.skinning,Z.morphTargets=B.morphTargets,Z.morphNormals=B.morphNormals,Z.morphColors=B.morphColors,Z.morphTargetsCount=B.morphTargetsCount,Z.numClippingPlanes=B.numClippingPlanes,Z.numIntersection=B.numClipIntersection,Z.vertexAlphas=B.vertexAlphas,Z.vertexTangents=B.vertexTangents,Z.toneMapping=B.toneMapping}function Up(T,B){if(T.length===0)return null;if(T.length===1)return T[0].texture!==null?T[0]:null;x.setFromMatrixPosition(B.matrixWorld);for(let Z=0,V=T.length;Z<V;Z++){let G=T[Z];if(G.texture!==null&&G.boundingBox.containsPoint(x))return G}return null}function Np(T,B,Z,V,G){B.isScene!==!0&&(B=Vt),$.resetTextureUnits();let Rt=B.fog,Ut=V.isMeshStandardMaterial||V.isMeshLambertMaterial||V.isMeshPhongMaterial?B.environment:null,wt=rt===null?A.outputColorSpace:rt.isXRRenderTarget===!0?rt.texture.colorSpace:de.workingColorSpace,Ft=V.isMeshStandardMaterial||V.isMeshLambertMaterial&&!V.envMap||V.isMeshPhongMaterial&&!V.envMap,kt=mt.get(V.envMap||Ut,Ft),oe=V.vertexColors===!0&&!!Z.attributes.color&&Z.attributes.color.itemSize===4,ue=!!Z.attributes.tangent&&(!!V.normalMap||V.anisotropy>0),Ot=!!Z.morphAttributes.position,Ee=!!Z.morphAttributes.normal,Je=!!Z.morphAttributes.color,Ne=Yn;V.toneMapped&&(rt===null||rt.isXRRenderTarget===!0)&&(Ne=A.toneMapping);let Le=Z.morphAttributes.position||Z.morphAttributes.normal||Z.morphAttributes.color,xn=Le!==void 0?Le.length:0,Dt=W.get(V),In=E.state.lights;if(ct===!0&&(dt===!0||T!==tt)){let Ue=T===tt&&V.id===J;ot.setState(V,T,Ue)}let xe=!1;V.version===Dt.__version?(Dt.needsLights&&Dt.lightsStateVersion!==In.state.version||Dt.outputColorSpace!==wt||G.isBatchedMesh&&Dt.batching===!1||!G.isBatchedMesh&&Dt.batching===!0||G.isBatchedMesh&&Dt.batchingColor===!0&&G._colorsTexture===null||G.isBatchedMesh&&Dt.batchingColor===!1&&G._colorsTexture!==null||G.isInstancedMesh&&Dt.instancing===!1||!G.isInstancedMesh&&Dt.instancing===!0||G.isSkinnedMesh&&Dt.skinning===!1||!G.isSkinnedMesh&&Dt.skinning===!0||G.isInstancedMesh&&Dt.instancingColor===!0&&G.instanceColor===null||G.isInstancedMesh&&Dt.instancingColor===!1&&G.instanceColor!==null||G.isInstancedMesh&&Dt.instancingMorph===!0&&G.morphTexture===null||G.isInstancedMesh&&Dt.instancingMorph===!1&&G.morphTexture!==null||Dt.envMap!==kt||V.fog===!0&&Dt.fog!==Rt||Dt.numClippingPlanes!==void 0&&(Dt.numClippingPlanes!==ot.numPlanes||Dt.numIntersection!==ot.numIntersection)||Dt.vertexAlphas!==oe||Dt.vertexTangents!==ue||Dt.morphTargets!==Ot||Dt.morphNormals!==Ee||Dt.morphColors!==Je||Dt.toneMapping!==Ne||Dt.morphTargetsCount!==xn||!!Dt.lightProbeGrid!=E.state.lightProbeGridArray.length>0)&&(xe=!0):(xe=!0,Dt.__version=V.version);let Kn=Dt.currentProgram;xe===!0&&(Kn=ia(V,B,G),U&&V.isNodeMaterial&&U.onUpdateProgram(V,Kn,Dt));let _i=!1,Ji=!1,Zs=!1,Ce=Kn.getUniforms(),Xe=Dt.uniforms;if(M.useProgram(Kn.program)&&(_i=!0,Ji=!0,Zs=!0),V.id!==J&&(J=V.id,Ji=!0),Dt.needsLights){let Ue=Up(E.state.lightProbeGridArray,G);Dt.lightProbeGrid!==Ue&&(Dt.lightProbeGrid=Ue,Ji=!0)}if(_i||tt!==T){M.buffers.depth.getReversed()&&T.reversedDepth!==!0&&(T._reversedDepth=!0,T.updateProjectionMatrix()),Ce.setValue(N,"projectionMatrix",T.projectionMatrix),Ce.setValue(N,"viewMatrix",T.matrixWorldInverse);let Ki=Ce.map.cameraPosition;Ki!==void 0&&Ki.setValue(N,yt.setFromMatrixPosition(T.matrixWorld)),R.logarithmicDepthBuffer&&Ce.setValue(N,"logDepthBufFC",2/(Math.log(T.far+1)/Math.LN2)),(V.isMeshPhongMaterial||V.isMeshToonMaterial||V.isMeshLambertMaterial||V.isMeshBasicMaterial||V.isMeshStandardMaterial||V.isShaderMaterial)&&Ce.setValue(N,"isOrthographic",T.isOrthographicCamera===!0),tt!==T&&(tt=T,Ji=!0,Zs=!0)}if(Dt.needsLights&&(In.state.sunShadowMap.length>0&&Ce.setValue(N,"sunShadowMap",In.state.sunShadowMap,$),In.state.directionalShadowMap.length>0&&Ce.setValue(N,"directionalShadowMap",In.state.directionalShadowMap,$),In.state.spotShadowMap.length>0&&Ce.setValue(N,"spotShadowMap",In.state.spotShadowMap,$),In.state.pointShadowMap.length>0&&Ce.setValue(N,"pointShadowMap",In.state.pointShadowMap,$)),G.isSkinnedMesh){Ce.setOptional(N,G,"bindMatrix"),Ce.setOptional(N,G,"bindMatrixInverse");let Ue=G.skeleton;Ue&&(Ue.boneTexture===null&&Ue.computeBoneTexture(),Ce.setValue(N,"boneTexture",Ue.boneTexture,$))}G.isBatchedMesh&&(Ce.setOptional(N,G,"batchingTexture"),Ce.setValue(N,"batchingTexture",G._matricesTexture,$),Ce.setOptional(N,G,"batchingIdTexture"),Ce.setValue(N,"batchingIdTexture",G._indirectTexture,$),Ce.setOptional(N,G,"batchingColorTexture"),G._colorsTexture!==null&&Ce.setValue(N,"batchingColorTexture",G._colorsTexture,$));let $i=Z.morphAttributes;if(($i.position!==void 0||$i.normal!==void 0||$i.color!==void 0)&&F.update(G,Z,Kn),(Ji||Dt.receiveShadow!==G.receiveShadow)&&(Dt.receiveShadow=G.receiveShadow,Ce.setValue(N,"receiveShadow",G.receiveShadow)),(V.isMeshStandardMaterial||V.isMeshLambertMaterial||V.isMeshPhongMaterial)&&V.envMap===null&&B.environment!==null&&(Xe.envMapIntensity.value=B.environmentIntensity),Xe.dfgLUT!==void 0&&(Xe.dfgLUT.value=ny()),Ji){if(Ce.setValue(N,"toneMappingExposure",A.toneMappingExposure),Dt.needsLights&&Fp(Xe,Zs),Rt&&V.fog===!0&&zt.refreshFogUniforms(Xe,Rt),zt.refreshMaterialUniforms(Xe,V,nt,K,E.state.transmissionRenderTarget[T.id]),Dt.needsLights&&Dt.lightProbeGrid){let Ue=Dt.lightProbeGrid;Xe.probesSH.value=Ue.texture,Xe.probesMin.value.copy(Ue.boundingBox.min),Xe.probesMax.value.copy(Ue.boundingBox.max),Xe.probesResolution.value.copy(Ue.resolution)}Br.upload(N,Fu(Dt),Xe,$)}if(V.isShaderMaterial&&V.uniformsNeedUpdate===!0&&(Br.upload(N,Fu(Dt),Xe,$),V.uniformsNeedUpdate=!1),V.isSpriteMaterial&&Ce.setValue(N,"center",G.center),Ce.setValue(N,"modelViewMatrix",G.modelViewMatrix),Ce.setValue(N,"normalMatrix",G.normalMatrix),Ce.setValue(N,"modelMatrix",G.matrixWorld),V.uniformsGroups!==void 0){let Ue=V.uniformsGroups;for(let Ki=0,Js=Ue.length;Ki<Js;Ki++){let zu=Ue[Ki];Y.update(zu,Kn),Y.bind(zu,Kn)}}return Kn}function Fp(T,B){T.ambientLightColor.needsUpdate=B,T.lightProbe.needsUpdate=B,T.sunLights.needsUpdate=B,T.sunLightShadows.needsUpdate=B,T.directionalLights.needsUpdate=B,T.directionalLightShadows.needsUpdate=B,T.pointLights.needsUpdate=B,T.pointLightShadows.needsUpdate=B,T.spotLights.needsUpdate=B,T.spotLightShadows.needsUpdate=B,T.rectAreaLights.needsUpdate=B,T.hemisphereLights.needsUpdate=B}function Op(T){return T.isMeshLambertMaterial||T.isMeshToonMaterial||T.isMeshPhongMaterial||T.isMeshStandardMaterial||T.isShadowMaterial||T.isShaderMaterial&&T.lights===!0}this.getActiveCubeFace=function(){return H},this.getActiveMipmapLevel=function(){return X},this.getRenderTarget=function(){return rt},this.setRenderTargetTextures=function(T,B,Z){let V=W.get(T);V.__autoAllocateDepthBuffer=T.resolveDepthBuffer===!1,V.__autoAllocateDepthBuffer===!1&&(V.__useRenderToTexture=!1),W.get(T.texture).__webglTexture=B,W.get(T.depthTexture).__webglTexture=V.__autoAllocateDepthBuffer?void 0:Z,V.__hasExternalTextures=!0},this.setRenderTargetFramebuffer=function(T,B){let Z=W.get(T);Z.__webglFramebuffer=B,Z.__useDefaultFramebuffer=B===void 0},this.setRenderTarget=function(T,B=0,Z=0){rt=T,H=B,X=Z;let V=null,G=!1,Rt=!1;if(T){let wt=W.get(T);if(wt.__useDefaultFramebuffer!==void 0){M.bindFramebuffer(N.FRAMEBUFFER,wt.__webglFramebuffer),et.copy(T.viewport),Lt.copy(T.scissor),Ct=T.scissorTest,M.viewport(et),M.scissor(Lt),M.setScissorTest(Ct),J=-1;return}else if(wt.__webglFramebuffer===void 0)$.setupRenderTarget(T);else if(wt.__hasExternalTextures)$.rebindTextures(T,W.get(T.texture).__webglTexture,W.get(T.depthTexture).__webglTexture);else if(T.depthBuffer){let oe=T.depthTexture;if(wt.__boundDepthTexture!==oe){if(oe!==null&&W.has(oe)&&(T.width!==oe.image.width||T.height!==oe.image.height))throw new Error("THREE.WebGLRenderer: Attached DepthTexture is initialized to the incorrect size.");$.setupDepthRenderbuffer(T)}}let Ft=T.texture;(Ft.isData3DTexture||Ft.isDataArrayTexture||Ft.isCompressedArrayTexture)&&(Rt=!0);let kt=W.get(T).__webglFramebuffer;T.isWebGLCubeRenderTarget?(Array.isArray(kt[B])?V=kt[B][Z]:V=kt[B],G=!0):T.samples>0&&$.useMultisampledRTT(T)===!1?V=W.get(T).__webglMultisampledFramebuffer:Array.isArray(kt)?V=kt[Z]:V=kt,et.copy(T.viewport),Lt.copy(T.scissor),Ct=T.scissorTest}else et.copy(St).multiplyScalar(nt).floor(),Lt.copy(qt).multiplyScalar(nt).floor(),Ct=le;if(Z!==0&&(V=P),M.bindFramebuffer(N.FRAMEBUFFER,V)&&M.drawBuffers(T,V),M.viewport(et),M.scissor(Lt),M.setScissorTest(Ct),G){let wt=W.get(T.texture);N.framebufferTexture2D(N.FRAMEBUFFER,N.COLOR_ATTACHMENT0,N.TEXTURE_CUBE_MAP_POSITIVE_X+B,wt.__webglTexture,Z)}else if(Rt){let wt=B;for(let Ft=0;Ft<T.textures.length;Ft++){let kt=W.get(T.textures[Ft]);N.framebufferTextureLayer(N.FRAMEBUFFER,N.COLOR_ATTACHMENT0+Ft,kt.__webglTexture,Z,wt)}}else if(T!==null&&Z!==0){let wt=W.get(T.texture);N.framebufferTexture2D(N.FRAMEBUFFER,N.COLOR_ATTACHMENT0,N.TEXTURE_2D,wt.__webglTexture,Z)}J=-1};function Bu(T){let B=W.get(T);return(B.__readFormat!==T.format||B.__readType!==T.type)&&(B.__readFormat=T.format,B.__readType=T.type,B.__formatReadable=R.textureFormatReadable(T.format),B.__typeReadable=R.textureTypeReadable(T.type)),B}this.readRenderTargetPixels=function(T,B,Z,V,G,Rt,Ut,wt=0){if(!(T&&T.isWebGLRenderTarget)){Jt("WebGLRenderer.readRenderTargetPixels: renderTarget is not THREE.WebGLRenderTarget.");return}let Ft=W.get(T).__webglFramebuffer;if(T.isWebGLCubeRenderTarget&&Ut!==void 0&&(Ft=Ft[Ut]),Ft){M.bindFramebuffer(N.FRAMEBUFFER,Ft);try{let kt=T.textures[wt],oe=kt.format,ue=kt.type;T.textures.length>1&&N.readBuffer(N.COLOR_ATTACHMENT0+wt);let Ot=Bu(kt);if(Ot.__formatReadable===!1){Jt("WebGLRenderer.readRenderTargetPixels: renderTarget is not in RGBA or implementation defined format.");return}if(Ot.__typeReadable===!1){Jt("WebGLRenderer.readRenderTargetPixels: renderTarget is not in UnsignedByteType or implementation defined type.");return}B>=0&&B<=T.width-V&&Z>=0&&Z<=T.height-G&&N.readPixels(B,Z,V,G,_t.convert(oe),_t.convert(ue),Rt)}finally{let kt=rt!==null?W.get(rt).__webglFramebuffer:null;M.bindFramebuffer(N.FRAMEBUFFER,kt)}}},this.readRenderTargetPixelsAsync=async function(T,B,Z,V,G,Rt,Ut,wt=0){if(!(T&&T.isWebGLRenderTarget))throw new Error("THREE.WebGLRenderer.readRenderTargetPixels: renderTarget is not THREE.WebGLRenderTarget.");let Ft=W.get(T).__webglFramebuffer;if(T.isWebGLCubeRenderTarget&&Ut!==void 0&&(Ft=Ft[Ut]),Ft)if(B>=0&&B<=T.width-V&&Z>=0&&Z<=T.height-G){M.bindFramebuffer(N.FRAMEBUFFER,Ft);let kt=T.textures[wt],oe=kt.format,ue=kt.type;T.textures.length>1&&N.readBuffer(N.COLOR_ATTACHMENT0+wt);let Ot=Bu(kt);if(Ot.__formatReadable===!1)throw new Error("THREE.WebGLRenderer.readRenderTargetPixelsAsync: renderTarget is not in RGBA or implementation defined format.");if(Ot.__typeReadable===!1)throw new Error("THREE.WebGLRenderer.readRenderTargetPixelsAsync: renderTarget is not in UnsignedByteType or implementation defined type.");let Ee=N.createBuffer();N.bindBuffer(N.PIXEL_PACK_BUFFER,Ee),N.bufferData(N.PIXEL_PACK_BUFFER,Rt.byteLength,N.STREAM_READ),N.readPixels(B,Z,V,G,_t.convert(oe),_t.convert(ue),0),N.bindBuffer(N.PIXEL_PACK_BUFFER,null);let Je=rt!==null?W.get(rt).__webglFramebuffer:null;M.bindFramebuffer(N.FRAMEBUFFER,Je);let Ne=N.fenceSync(N.SYNC_GPU_COMMANDS_COMPLETE,0);return N.flush(),await sf(N,Ne,4),N.bindBuffer(N.PIXEL_PACK_BUFFER,Ee),N.getBufferSubData(N.PIXEL_PACK_BUFFER,0,Rt),N.bindBuffer(N.PIXEL_PACK_BUFFER,null),N.deleteBuffer(Ee),N.deleteSync(Ne),Rt}else throw new Error("THREE.WebGLRenderer.readRenderTargetPixelsAsync: requested read bounds are out of range.")},this.copyFramebufferToTexture=function(T,B=null,Z=0){let V=Math.pow(2,-Z),G=Math.floor(T.image.width*V),Rt=Math.floor(T.image.height*V),Ut=B!==null?B.x:0,wt=B!==null?B.y:0;$.setTexture2D(T,0),N.copyTexSubImage2D(N.TEXTURE_2D,Z,0,0,Ut,wt,G,Rt),M.unbindTexture()},this.copyTextureToTexture=function(T,B,Z=null,V=null,G=0,Rt=0){let Ut,wt,Ft,kt,oe,ue,Ot,Ee,Je,Ne=T.isCompressedTexture?T.mipmaps[Rt]:T.image;if(Z!==null)Ut=Z.max.x-Z.min.x,wt=Z.max.y-Z.min.y,Ft=Z.isBox3?Z.max.z-Z.min.z:1,kt=Z.min.x,oe=Z.min.y,ue=Z.isBox3?Z.min.z:0;else{let Xe=Math.pow(2,-G);Ut=Math.floor(Ne.width*Xe),wt=Math.floor(Ne.height*Xe),T.isDataArrayTexture?Ft=Ne.depth:T.isData3DTexture?Ft=Math.floor(Ne.depth*Xe):Ft=1,kt=0,oe=0,ue=0}V!==null?(Ot=V.x,Ee=V.y,Je=V.z):(Ot=0,Ee=0,Je=0);let Le=_t.convert(B.format),xn=_t.convert(B.type),Dt;B.isData3DTexture?($.setTexture3D(B,0),Dt=N.TEXTURE_3D):B.isDataArrayTexture||B.isCompressedArrayTexture?($.setTexture2DArray(B,0),Dt=N.TEXTURE_2D_ARRAY):($.setTexture2D(B,0),Dt=N.TEXTURE_2D),M.activeTexture(N.TEXTURE0),M.pixelStorei(N.UNPACK_FLIP_Y_WEBGL,B.flipY),M.pixelStorei(N.UNPACK_PREMULTIPLY_ALPHA_WEBGL,B.premultiplyAlpha),M.pixelStorei(N.UNPACK_ALIGNMENT,B.unpackAlignment);let In=M.getParameter(N.UNPACK_ROW_LENGTH),xe=M.getParameter(N.UNPACK_IMAGE_HEIGHT),Kn=M.getParameter(N.UNPACK_SKIP_PIXELS),_i=M.getParameter(N.UNPACK_SKIP_ROWS),Ji=M.getParameter(N.UNPACK_SKIP_IMAGES);M.pixelStorei(N.UNPACK_ROW_LENGTH,Ne.width),M.pixelStorei(N.UNPACK_IMAGE_HEIGHT,Ne.height),M.pixelStorei(N.UNPACK_SKIP_PIXELS,kt),M.pixelStorei(N.UNPACK_SKIP_ROWS,oe),M.pixelStorei(N.UNPACK_SKIP_IMAGES,ue);let Zs=T.isDataArrayTexture||T.isData3DTexture,Ce=B.isDataArrayTexture||B.isData3DTexture;if(T.isDepthTexture){let Xe=W.get(T),$i=W.get(B),Ue=W.get(Xe.__renderTarget),Ki=W.get($i.__renderTarget);M.bindFramebuffer(N.READ_FRAMEBUFFER,Ue.__webglFramebuffer),M.bindFramebuffer(N.DRAW_FRAMEBUFFER,Ki.__webglFramebuffer);for(let Js=0;Js<Ft;Js++)Zs&&(N.framebufferTextureLayer(N.READ_FRAMEBUFFER,N.COLOR_ATTACHMENT0,W.get(T).__webglTexture,G,ue+Js),N.framebufferTextureLayer(N.DRAW_FRAMEBUFFER,N.COLOR_ATTACHMENT0,W.get(B).__webglTexture,Rt,Je+Js)),N.blitFramebuffer(kt,oe,Ut,wt,Ot,Ee,Ut,wt,N.DEPTH_BUFFER_BIT,N.NEAREST);M.bindFramebuffer(N.READ_FRAMEBUFFER,null),M.bindFramebuffer(N.DRAW_FRAMEBUFFER,null)}else if(G!==0||T.isRenderTargetTexture||W.has(T)){let Xe=W.get(T),$i=W.get(B);M.bindFramebuffer(N.READ_FRAMEBUFFER,I),M.bindFramebuffer(N.DRAW_FRAMEBUFFER,z);for(let Ue=0;Ue<Ft;Ue++)Zs?N.framebufferTextureLayer(N.READ_FRAMEBUFFER,N.COLOR_ATTACHMENT0,Xe.__webglTexture,G,ue+Ue):N.framebufferTexture2D(N.READ_FRAMEBUFFER,N.COLOR_ATTACHMENT0,N.TEXTURE_2D,Xe.__webglTexture,G),Ce?N.framebufferTextureLayer(N.DRAW_FRAMEBUFFER,N.COLOR_ATTACHMENT0,$i.__webglTexture,Rt,Je+Ue):N.framebufferTexture2D(N.DRAW_FRAMEBUFFER,N.COLOR_ATTACHMENT0,N.TEXTURE_2D,$i.__webglTexture,Rt),G!==0?N.blitFramebuffer(kt,oe,Ut,wt,Ot,Ee,Ut,wt,N.COLOR_BUFFER_BIT,N.NEAREST):Ce?N.copyTexSubImage3D(Dt,Rt,Ot,Ee,Je+Ue,kt,oe,Ut,wt):N.copyTexSubImage2D(Dt,Rt,Ot,Ee,kt,oe,Ut,wt);M.bindFramebuffer(N.READ_FRAMEBUFFER,null),M.bindFramebuffer(N.DRAW_FRAMEBUFFER,null)}else Ce?T.isDataTexture||T.isData3DTexture?N.texSubImage3D(Dt,Rt,Ot,Ee,Je,Ut,wt,Ft,Le,xn,Ne.data):B.isCompressedArrayTexture?N.compressedTexSubImage3D(Dt,Rt,Ot,Ee,Je,Ut,wt,Ft,Le,Ne.data):N.texSubImage3D(Dt,Rt,Ot,Ee,Je,Ut,wt,Ft,Le,xn,Ne):T.isDataTexture?N.texSubImage2D(N.TEXTURE_2D,Rt,Ot,Ee,Ut,wt,Le,xn,Ne.data):T.isCompressedTexture?N.compressedTexSubImage2D(N.TEXTURE_2D,Rt,Ot,Ee,Ne.width,Ne.height,Le,Ne.data):N.texSubImage2D(N.TEXTURE_2D,Rt,Ot,Ee,Ut,wt,Le,xn,Ne);M.pixelStorei(N.UNPACK_ROW_LENGTH,In),M.pixelStorei(N.UNPACK_IMAGE_HEIGHT,xe),M.pixelStorei(N.UNPACK_SKIP_PIXELS,Kn),M.pixelStorei(N.UNPACK_SKIP_ROWS,_i),M.pixelStorei(N.UNPACK_SKIP_IMAGES,Ji),Rt===0&&B.generateMipmaps&&N.generateMipmap(Dt),M.unbindTexture()},this.initRenderTarget=function(T){W.get(T).__webglFramebuffer===void 0&&$.setupRenderTarget(T)},this.initTexture=function(T){T.isCubeTexture?$.setTextureCube(T,0):T.isData3DTexture?$.setTexture3D(T,0):T.isDataArrayTexture||T.isCompressedArrayTexture?$.setTexture2DArray(T,0):$.setTexture2D(T,0),M.unbindTexture()},this.resetState=function(){H=0,X=0,rt=null,M.reset(),xt.reset()},typeof __THREE_DEVTOOLS__<"u"&&__THREE_DEVTOOLS__.dispatchEvent(new CustomEvent("observe",{detail:this}))}get coordinateSystem(){return ci}get outputColorSpace(){return this._outputColorSpace}set outputColorSpace(t){this._outputColorSpace=t;let e=this.getContext();e.drawingBufferColorSpace=de._getDrawingBufferColorSpace(t),e.unpackColorSpace=de._getUnpackColorSpace()}};var Wo=new D;function ii(n,t,e,i,s,r){let o=2*Math.PI*s/4,a=Math.max(r-2*s,0),l=Math.PI/4;Wo.copy(t),Wo[i]=0,Wo.normalize();let c=.5*o/(o+a),h=1-Wo.angleTo(n)/l;return Math.sign(Wo[e])===1?h*c:a/(o+a)+c+c*(1-h)}var Zn=class n extends bi{constructor(t=1,e=1,i=1,s=2,r=.1){let o=s*2+1;if(r=Math.min(t/2,e/2,i/2,r),super(1,1,1,o,o,o),this.type="RoundedBoxGeometry",this.parameters={width:t,height:e,depth:i,segments:s,radius:r},o===1)return;let a=this.toNonIndexed();this.index=null,this.attributes.position=a.attributes.position,this.attributes.normal=a.attributes.normal,this.attributes.uv=a.attributes.uv;let l=new D,c=new D,h=new D(t,e,i).divideScalar(2).subScalar(r),u=this.attributes.position.array,d=this.attributes.normal.array,f=this.attributes.uv.array,p=u.length/6,_=new D,m=.5/o;for(let g=0,y=0;g<u.length;g+=3,y+=2)switch(l.fromArray(u,g),c.copy(l),c.x-=Math.sign(c.x)*m,c.y-=Math.sign(c.y)*m,c.z-=Math.sign(c.z)*m,c.normalize(),u[g+0]=h.x*Math.sign(l.x)+c.x*r,u[g+1]=h.y*Math.sign(l.y)+c.y*r,u[g+2]=h.z*Math.sign(l.z)+c.z*r,d[g+0]=c.x,d[g+1]=c.y,d[g+2]=c.z,Math.floor(g/p)){case 0:_.set(1,0,0),f[y+0]=ii(_,c,"z","y",r,i),f[y+1]=1-ii(_,c,"y","z",r,e);break;case 1:_.set(-1,0,0),f[y+0]=1-ii(_,c,"z","y",r,i),f[y+1]=1-ii(_,c,"y","z",r,e);break;case 2:_.set(0,1,0),f[y+0]=1-ii(_,c,"x","z",r,t),f[y+1]=ii(_,c,"z","x",r,i);break;case 3:_.set(0,-1,0),f[y+0]=1-ii(_,c,"x","z",r,t),f[y+1]=1-ii(_,c,"z","x",r,i);break;case 4:_.set(0,0,1),f[y+0]=1-ii(_,c,"x","y",r,t),f[y+1]=1-ii(_,c,"y","x",r,e);break;case 5:_.set(0,0,-1),f[y+0]=ii(_,c,"x","y",r,t),f[y+1]=1-ii(_,c,"y","x",r,e);break}}static fromJSON(t){return new n(t.width,t.height,t.depth,t.segments,t.radius)}};function Di(n,t=!1){let e=n[0].index!==null,i=new Set(Object.keys(n[0].attributes)),s=new Set(Object.keys(n[0].morphAttributes)),r={},o={},a=n[0].morphTargetsRelative,l=new Pe,c=0;for(let h=0;h<n.length;++h){let u=n[h],d=0;if(e!==(u.index!==null))return console.error("THREE.BufferGeometryUtils: .mergeGeometries() failed with geometry at index "+h+". All geometries must have compatible attributes; make sure index attribute exists among all geometries, or in none of them."),null;for(let f in u.attributes){if(!i.has(f))return console.error("THREE.BufferGeometryUtils: .mergeGeometries() failed with geometry at index "+h+'. All geometries must have compatible attributes; make sure "'+f+'" attribute exists among all geometries, or in none of them.'),null;r[f]===void 0&&(r[f]=[]),r[f].push(u.attributes[f]),d++}if(d!==i.size)return console.error("THREE.BufferGeometryUtils: .mergeGeometries() failed with geometry at index "+h+". Make sure all geometries have the same number of attributes."),null;if(a!==u.morphTargetsRelative)return console.error("THREE.BufferGeometryUtils: .mergeGeometries() failed with geometry at index "+h+". .morphTargetsRelative must be consistent throughout all geometries."),null;for(let f in u.morphAttributes){if(!s.has(f))return console.error("THREE.BufferGeometryUtils: .mergeGeometries() failed with geometry at index "+h+".  .morphAttributes must be consistent throughout all geometries."),null;o[f]===void 0&&(o[f]=[]),o[f].push(u.morphAttributes[f])}if(t){let f;if(e)f=u.index.count;else if(u.attributes.position!==void 0)f=u.attributes.position.count;else return console.error("THREE.BufferGeometryUtils: .mergeGeometries() failed with geometry at index "+h+". The geometry must have either an index or a position attribute"),null;l.addGroup(c,f,h),c+=f}}if(e){let h=0,u=[];for(let d=0;d<n.length;++d){let f=n[d].index;for(let p=0;p<f.count;++p)u.push(f.getX(p)+h);h+=n[d].attributes.position.count}l.setIndex(u)}for(let h in r){let u=Vf(r[h]);if(!u)return console.error("THREE.BufferGeometryUtils: .mergeGeometries() failed while trying to merge the "+h+" attribute."),null;l.setAttribute(h,u)}for(let h in o){let u=o[h][0].length;if(u!==0){l.morphAttributes=l.morphAttributes||{},l.morphAttributes[h]=[];for(let d=0;d<u;++d){let f=[];for(let _=0;_<o[h].length;++_)f.push(o[h][_][d]);let p=Vf(f);if(!p)return console.error("THREE.BufferGeometryUtils: .mergeGeometries() failed while trying to merge the "+h+" morphAttribute."),null;l.morphAttributes[h].push(p)}}}return l}function Vf(n){let t,e,i,s=-1,r=0;for(let c=0;c<n.length;++c){let h=n[c];if(t===void 0&&(t=h.array.constructor),t!==h.array.constructor)return console.error("THREE.BufferGeometryUtils: .mergeAttributes() failed. BufferAttribute.array must be of consistent array types across matching attributes."),null;if(e===void 0&&(e=h.itemSize),e!==h.itemSize)return console.error("THREE.BufferGeometryUtils: .mergeAttributes() failed. BufferAttribute.itemSize must be consistent across matching attributes."),null;if(i===void 0&&(i=h.normalized),i!==h.normalized)return console.error("THREE.BufferGeometryUtils: .mergeAttributes() failed. BufferAttribute.normalized must be consistent across matching attributes."),null;if(s===-1&&(s=h.gpuType),s!==h.gpuType)return console.error("THREE.BufferGeometryUtils: .mergeAttributes() failed. BufferAttribute.gpuType must be consistent across matching attributes."),null;r+=h.count*e}let o=new t(r),a=new un(o,e,i),l=0;for(let c=0;c<n.length;++c){let h=n[c];if(h.isInterleavedBufferAttribute){let u=l/e;for(let d=0,f=h.count;d<f;d++)for(let p=0;p<e;p++){let _=h.getComponent(d,p);a.setComponent(d+u,p,_)}}else o.set(h.array,l);l+=h.count*e}return s!==void 0&&(a.gpuType=s),a}function ht(n,t,e,i,s,r,o,a,l=0){let c=Math.min(l,t*.49,e*.49,i*.49),h=c>0?new Zn(t,e,i,1,c):new bi(t,e,i),u=new Ht(h,a);return u.position.set(s,r,o),n.add(u),u}function pn(n){let t=new Map;for(let e of n.children)!e.isMesh||e.isInstancedMesh||Array.isArray(e.material)||(t.has(e.material)||t.set(e.material,[]),t.get(e.material).push(e));for(let[e,i]of t){if(i.length<2)continue;let s=i.map(o=>(o.updateMatrix(),(o.geometry.index?o.geometry.toNonIndexed():o.geometry.clone()).applyMatrix4(o.matrix))),r=Di(s);for(let o of s)o.dispose();if(r){for(let o of i)n.remove(o),o.geometry.dispose();n.add(new Ht(r,e))}}}function Gf(n,t=new Set){n.updateMatrixWorld(!0);let e=new pe().copy(n.matrixWorld).invert(),i=new pe,s=new Map,r=o=>{for(let a of o.children)t.has(a)||(a.isMesh&&!a.isInstancedMesh&&!Array.isArray(a.material)&&!a.material.transparent&&!a.children.length?(s.has(a.material)||s.set(a.material,[]),s.get(a.material).push(a)):r(a))};r(n);for(let[o,a]of s){if(a.length<2)continue;let l=a.map(h=>(i.multiplyMatrices(e,h.matrixWorld),(h.geometry.index?h.geometry.toNonIndexed():h.geometry.clone()).applyMatrix4(i))),c=Di(l);for(let h of l)h.dispose();if(c){for(let h of a)h.parent.remove(h),h.geometry.dispose();n.add(new Ht(c,o))}}}function Wt(n,t,e,i,s,r,o,a=16){let l=new Ht(new Ei(t,t,e,a),o);return l.position.set(i,s,r),n.add(l),l}function Q(n,t,e,i=0,s=0,r=new Ve){let o=i-n/2,a=s-t/2,l=o+n,c=a+t;return e=Math.min(e,n/2,t/2),r.moveTo(o+e,a),r.lineTo(l-e,a),r.quadraticCurveTo(l,a,l,a+e),r.lineTo(l,c-e),r.quadraticCurveTo(l,c,l-e,c),r.lineTo(o+e,c),r.quadraticCurveTo(o,c,o,c-e),r.lineTo(o,a+e),r.quadraticCurveTo(o,a,o+e,a),r.closePath(),r}function Oe(n,t,e=0,i=0){let s=new jt;return s.absarc(e,i,t,0,Math.PI*2,!0),n.holes.push(s),s}function Pt(n,t,e,i,s,r,o,a=0,l=6,c=2){let h=new os(t,{depth:e,curveSegments:l,bevelEnabled:a>0,bevelSize:a,bevelThickness:a,bevelSegments:c});h.clearGroups(),h.translate(0,0,-e/2);let u=new Ht(h,o);return u.position.set(i,s,r),n.add(u),u}function vt(n,t,e,i,s,r,o,a,l,c=0,h=6){let u=Pt(n,Q(t,e,i),s,r,o,a,l,c,h);return u.rotation.x=-Math.PI/2,u}function Ie(n,t,e,i,s,r,o=32){let a=new as(t.map(([c,h])=>new at(c,h)),o),l=new Ht(a,r);return l.position.set(e,i,s),n.add(l),l}function En(n,t,e,i,s=28,r=7){let o=new wr(t.map(([l,c,h])=>new D(l,c,h))),a=new Ht(new To(o,s,e,r,!1),i);return n.add(a),a}function Vs(n,t,e){let i=new Ve;i.moveTo(.18,-.05),i.quadraticCurveTo(.41,-.24,.82,-.45),i.quadraticCurveTo(.93,-.4,.97,-.16),i.quadraticCurveTo(.66,.18,.21,.15),i.closePath();let s=new os(i,{depth:t/n,bevelEnabled:!1,curveSegments:5});s.scale(n,n,n),s.translate(0,0,-t/2);let r=Array.from({length:e},(a,l)=>s.clone().rotateZ(l*Math.PI*2/e)),o=Di(r);for(let a of r)a.dispose();return s.dispose(),o}var iu=-Math.PI/2,Qh=.375,Xo=1.214,qo=1.57,eu=1.402,nu=-.018;function It(n,t,e,i,s,r,o,a,l=0){return ht(n,t,e,i,s,r,o,a,Math.min(t,e,i)<.045?0:l)}function He(n,t,e,i,s,r,o,a=0,l=6){return Pt(n,t,e,i,s,r,o,t.holes.length>=3?0:a,l,1)}function Ui(n,t,e,i,s,r,o,a,l,c=0,h=6){return He(n,Q(t,e,i),s,r,o,a,l,c,h).rotateX(-Math.PI/2)}function Tn(n,t,e,i,s,r,o,a=0,l=6){let c=He(n,t,e,i,s,r,o,a,l);return c.rotation.y=iu,c}function Yo(n,t,e,i,s,r,o,a=20){let l=Wt(n,t,e,i,s,r,o,a);return l.rotation.z=Math.PI/2,l}function Jn(n,t,e,i,s,r,o,a="side"){a==="side"?(Yo(n,s,.006,t,e,i,r,12),It(n,.0015,s*.27,s*1.22,t-.0036,e,i,o).rotation.x=.48):(Wt(n,s,.006,t,e,i,r,12),It(n,s*1.22,.0015,s*.27,t,e+.0036,i,o).rotation.y=.48)}function Ge(n,t,e,i,s,r){n.holes.push(Q(t,e,i,s,r,new jt))}function tu(n,t,e,i,s,r,o){Yo(n,s,r,t-r/2,e,i,o.edge,10),Yo(n,s*.86,.003,t-r-.001,e,i,o.tin,10);let a=It(n,.0015,s*.23,s*1.08,t-r-.0033,e,i,o.dark);a.rotation.x=.55}function iy(n,t,e,i,s,r,o){It(n,.014,s,r,t-.011,e,i,o.dark,.004);for(let a of[-1,1])for(let l=0;l<7;l++){let c=i+(l-3)*r*.116;It(n,.002,.013,r*.052,t-.001,e+a*(s/2+.003),c,o.tin)}}function lc(n,t,{id:e,x:i,y:s,z:r,axis:o,radius:a,depth:l,count:c,rate:h,blade:u=Vs(a,l,c),color:d=t.fan,trails:f=!1}){let p=new he;p.position.set(i,s,r),n.add(p),o==="side"&&(p.rotation.y=iu),o==="down"&&(p.rotation.x=Math.PI/2),o==="up"&&(p.rotation.x=-Math.PI/2);let _=new he;if(p.add(_),t.rotors.push({id:e,rotor:_,rate:h}),_.add(new Ht(u,d)),Wt(_,a*.263,l*1.55,0,0,.004,t.edge,26).rotation.x=Math.PI/2,Wt(_,a*.161,.005,0,0,.005+l*.78,t.trim,22).rotation.x=Math.PI/2,f){let m=new en({color:14214381,transparent:!0,opacity:0,depthWrite:!1});t.trails.push(m);for(let g of[.12,.24]){let y=new Ht(u.clone(),m);y.rotation.z=g,y.position.z=.003,_.add(y)}}return pn(_),p}function ac(n,t,e,i,s,r,o){Tn(n,Q(r,s,.021),.039,t,e,i,o.radiator,.003,5);let a=Math.floor(r/.023);for(let l=0;l<a;l++){let c=(l-(a-1)/2)*.023,h=Math.abs(c)/r;It(n,.017,s*(.83-.25*h),.009,t-.025,e+.007,i+c,l%5===0?o.tin:o.trim,.0025)}for(let l of[-r*.34,r*.34])Jn(n,t-.023,e-s*.36,i+l,.01,o.tin,o.dark)}function sy(){let n=document.createElement("canvas");n.width=768,n.height=1024;let t=n.getContext("2d"),e=n.width,i=n.height,s=(p,_)=>[(p-nu+Xo/2)/Xo*e,(eu+qo/2-_)/qo*i],r=241155,o=()=>(r=Math.imul(1664525,r)+1013904223>>>0)/4294967296,a=t.createLinearGradient(0,0,e,i);a.addColorStop(0,"#eef1f4"),a.addColorStop(.53,"#e9eef2"),a.addColorStop(1,"#e6ecf1"),t.fillStyle=a,t.fillRect(0,0,e,i);for(let p=0;p<6400;p++)t.fillStyle=p%2?"rgba(255,255,255,.5)":"rgba(120,140,158,.1)",t.fillRect(o()*e,o()*i,1+o(),1+o());let l=(p,_,m=1.5)=>{t.beginPath(),p.forEach(([g,y],b)=>{let[x,S]=s(g,y);b?t.lineTo(x,S):t.moveTo(x,S)}),t.strokeStyle=_,t.lineWidth=m,t.stroke()},c=(p,_,m=2.8)=>{let[g,y]=s(p,_);t.fillStyle="#dccb9f",t.beginPath(),t.arc(g,y,m,0,Math.PI*2),t.fill(),t.fillStyle="#f3f5f7",t.beginPath(),t.arc(g,y,m*.48,0,Math.PI*2),t.fill()},h=(p,_,m,g,y)=>{let[b,x]=s(p,_);t.fillStyle=y,t.fillRect(b-m/2,x-g/2,m,g)};for(let p=0;p<32;p++){let _=1.452+p*.016,m=-.101+p*.0018,g=p%8*.009;l([[m,_],[m+.081+g,_],[m+.119+g,_-.038],[.301+p%4*.045,_-.038]],p%4?"#c2ccd5":"#b3bfc9",1.25),c(.301+p%4*.045,_-.038,1.8)}for(let p=0;p<36;p++){let _=-.563+p*.0258,m=1.01+p%8*.023;l([[_,m],[_+.049,m-.049],[_+.049,.905+p%4*.011],[_+.093,.861+p%4*.011]],p%6?"#bfc9d2":"#b0bcc7",1.3),c(_+.093,.861+p%4*.011,2)}for(let p=0;p<18;p++){let _=.745+p*.076;l([[.552,_],[.499,_],[.43,_+.07],[.328-p%4*.05,_+.07]],"#bcc7d0",1.4),c(.328-p%4*.05,_+.07,2.5)}for(let p=0;p<255;p++){let _=-.592+o()*1.146,m=.643+o()*1.498;p%4===0?(h(_,m,5,2.4,"#d9cba6"),h(_+.012,m,5,2.4,"#d9cba6"),h(_+.006,m,4,2.4,"#eef1f4")):c(_,m,1.2+o()*1.1)}let u="#93a0ab";for(let[p,_,m,g]of[[-.225,1.732,.428,.455],[.257,1.746,.336,.638],[-.238,1.122,.602,.092],[-.087,.904,.55,.085],[.389,.917,.199,.259],[.225,1.342,.5,.089],[-.507,.745,.147,.107],[.463,.7,.15,.071]]){let[y,b]=s(p-m/2,_+g/2);t.strokeStyle="#bcc7d1",t.lineWidth=1.4,t.strokeRect(y,b,m/Xo*e,g/qo*i)}t.font="11px monospace",t.fillStyle=u;for(let[p,_,m]of[[-.35,1.445,"CPU SOCKET"],[.098,2.084,"DIMM A1   A2   B1   B2"],[-.542,1.271,"PCIe \xD716"],[.13,1.285,"M.2  2280"],[-.424,.808,"PCIe \xD74"],[.354,.76,"PCH"],[.318,.679,"F_PANEL"],[-.59,.683,"HD AUDIO"],[.379,1.511,"ATX 24P"]]){let[g,y]=s(p,_);t.fillText(m,g,y)}let d=new cn(n);d.colorSpace=Te,d.anisotropy=4;let f=new fn({map:d,roughness:.7,metalness:.12});return f.userData.ownsMap=!0,f}function ry(n,t){let e=Q(Xo,qo,.025);Tn(n,e,.023,Qh+.011,eu,nu,t.pcbEdge,.002,7);let i=new Ti(e,7),s=i.attributes.position,r=i.attributes.uv;for(let l=0;l<r.count;l++)r.setXY(l,s.getX(l)/Xo+.5,s.getY(l)/qo+.5);let o=new Ht(i,sy());o.position.set(Qh-.0045,eu,nu),o.rotation.y=iu,n.add(o);for(let l of[.667,1.43,2.137])for(let c of[-.564,.54])Jn(n,Qh-.007,l,c,.018,t.tin,t.dark);ac(n,.336,2.045,-.305,.147,.528,t),ac(n,.341,1.734,-.541,.438,.107,t);for(let l=0;l<8;l++){let c=-.502+l*.061;It(n,.032,.036,.041,.352,1.935,c,t.edge,.004),tu(n,.364,1.88,c,.015,.027,t)}for(let l=0;l<6;l++){let c=1.53+l*.065;It(n,.027,.038,.038,.352,c,-.455,t.edge,.003),tu(n,.364,c,-.404,.012,.024,t)}for(let l=0;l<4;l++){let c=.112+l*.083;It(n,.067,.644,.04,.346,1.744,c,l%2?t.edge:t.dark,.006),It(n,.003,.554,.01,.31,1.745,c,t.pcbEdge,.001);for(let h of[1.415,2.071])It(n,.077,.046,.046,.347,h,c,t.radiator,.005),It(n,.012,.016,.03,.303,h+.01,c,t.trim,.003);if(l===1||l===3){It(n,.126,.578,.03,.271,1.747,c,t.pcbEdge,.003);let h=Q(.05,.551,.016);Tn(n,h,.094,.263,1.745,c,t.radiator,.0035,8);for(let u=0;u<8;u++)It(n,.008,.038,.052,.213,1.509+u*.064,c,t.trim,.0028);Tn(n,Q(.025,.522,.012),.008,.205,1.746,c,t.diffuser,.0017,8)}}for(let[l,c,h]of[[1.122,-.224,.633],[.895,-.271,.504],[.78,-.414,.202]]){It(n,.064,.046,h,.343,l,c,t.dark,.004),It(n,.003,.013,h*.88,.309,l,c,t.pcbEdge,.001);for(let u of[-h*.425,h*.425])It(n,.02,.05,.022,.316,l,c+u,t.radiator,.003)}ac(n,.343,1.331,.154,.082,.556,t),ac(n,.334,.952,.381,.205,.267,t);let a=Ie(n,[[0,0],[.056,0],[.065,.005],[.065,.014],[.06,.019],[0,.019]],.347,.767,.203,t.tin,28);a.rotation.z=Math.PI/2,Yo(n,.072,.015,.358,.767,.203,t.edge,24),It(n,.008,.014,.054,.325,.811,.205,t.tin,.003);for(let[l,c]of[[.737,-.338],[.982,-.492],[1.487,.512],[1.254,-.455],[.806,.388]])iy(n,.368,l,c,.077,.079,t);for(let l=0;l<8;l++)tu(n,.367,.692+l*.064,-.531+l%2*.046,.013,.027,t);for(let l=0;l<9;l++){let c=-.428+l*.113;It(n,.024,.037,.047,.358,.639,c,t.edge,.003);for(let h=0;h<3;h++)It(n,.013,.003,.0035,.342,.638+(h-1)*.009,c+.013,t.gold)}for(let l=0;l<4;l++)It(n,.061,.044,.06,.343,.71+l*.052,.557,t.edge,.006),It(n,.003,.021,.042,.31,.71+l*.052,.557,t.dark,.003)}function oy(n,t){Tn(n,Q(.406,.399,.03),.03,.35,1.731,-.19,t.tin,.003,8),Tn(n,Q(.317,.309,.027),.055,.311,1.731,-.19,t.radiator,.006,8);for(let r of[-.211,.211])for(let o of[-.189,.189])It(n,.065,.04,.043,.33,1.731+r,-.19+o,t.edge,.005),Jn(n,.294,1.731+r,-.19+o,.014,t.tin,t.dark);for(let r=0;r<19;r++){let o=(r-9)*.0192,a=.386-.019*(Math.abs(r-9)/9);Ui(n,.221,a,.028,.009,.223,1.731+o,-.19,t.fin,0,2)}for(let r=0;r<4;r++){let o=.119+r*.021,a=r<2?-1:1,l=r%2,c=.156+l*.033;En(n,[[.307,1.731-.091,-.19+a*(o-l*.042)],[.286,1.731-.161,-.19+a*(o-l*.042)],[.225,1.731-.199,-.19+a*(o-l*.034)],[c,1.731-.179,-.19+a*(o-l*.041)],[c,1.731+.179,-.19+a*(o-l*.041)]],.0108,t.nickel,18,7),Wt(n,.014,.016,c,1.731+.184,-.19+a*(o-l*.041),t.nickel,16)}let s=Q(.424,.421,.043);Oe(s,.184),Tn(n,s,.044,.105,1.731,-.19,t.radiator,.004,10),lc(n,t,{id:"cpu",x:.086,y:1.731,z:-.19,axis:"side",radius:.175,depth:.02,count:9,rate:1.23});for(let r of[-.166,.166])for(let o of[-.169,.169])Jn(n,.079,1.731+r,-.19+o,.015,t.tin,t.dark);for(let r of[-.137,.137])En(n,[[.06,1.731+r,-.19-.198],[.093,1.731+r,-.19-.228],[.217,1.731+r,-.19-.228],[.24,1.731+r*.83,-.19-.207]],.005,t.tin,16,6);En(n,[[.106,1.731+.19,-.19-.183],[.139,1.731+.233,-.19-.227],[.223,1.731+.273,-.19-.202],[.338,1.731+.268,-.19-.16]],.008,t.edge,20,6)}function ay(n,t){It(n,.451,.17,.061,-.132,1.111,-.724,t.edge,.003);let r=Q(.471,.196,.017),o=[[-.158,.061],[-.052,.074],[.057,.074],[.162,.067]];for(let[d,f]of o)Ge(r,f,.042,.006,d,.039);for(let d=0;d<9;d++)Ge(r,.027,.022,.005,-.172+d*.043,-.044);He(n,r,.015,-.132,1.111,-.792,t.tin,0,3).rotation.y=Math.PI;for(let[d,f]of o)It(n,f*.86,.031,.01,-.132-d,1.111+.039,-.784,t.dark,.0015),It(n,f*.7,.006,.011,-.132-d,1.111+.036,-.793,t.trim,.001);Ui(n,.637,.95,.05,.027,-.046,1.111+.088,-.075-.1,t.pcbEdge,.0025,6);for(let d=0;d<33;d++){let f=-.605+d*.031;It(n,.527,.091,.018,-.046,1.111+.026,f,t.fin),d%4===0&&It(n,.535,.008,.01,-.046,1.111+.074,f,t.tin)}for(let d of[-.211,.198])En(n,[[-.046+d,1.111-.012,-.075-.484],[-.046+d,1.111+.002,-.075-.376],[-.046+d*.79,1.111+.014,-.075+.298],[-.046+d*.89,1.111+.025,-.075+.414],[-.046+d*.68,1.111+.061,-.075+.467]],.01,t.nickel,22,8);let a=Q(.642,1.165,.051);for(let d=0;d<9;d++)Ge(a,.026,.194,.009,-.195+d*.047,-.348);let l=[[-.081,-.071,.047,.016],[.081,-.071,.047,.016],[-.081,.071,.047,.016],[.081,.071,.047,.016]];for(let[d,f,p,_]of l)Ge(a,p,_,.007,d,f);He(n,a,.019,-.046,1.111+.119,-.075,t.radiator,.004,7).rotation.x=-Math.PI/2;for(let d of[-.205,.212])Ui(n,.028,.604,.012,.006,-.046+d,1.111+.133,-.075-.133,t.trim,.001,5),Ui(n,.056,.118,.015,.005,-.046+d*.72,1.111+.132,-.075+.182,t.edge,.001,5).rotation.y=.46;for(let d of[-.261,.269])for(let f of[-.507,.055,.504])Jn(n,-.046+d,1.111+.134,-.075+f,.011,t.tin,t.dark,"top");for(let d of[-.123,.123])for(let f of[-.111,.111]){let p=-.046+d,_=-.075+f-.121;Ie(n,[[.011,0],[.026,0],[.026,.002],[.024,.005],[.011,.005],[.011,0]],p,1.111+.135,_,t.stamped,24),Jn(n,p,1.111+.139,_,.013,t.tin,t.dark,"top")}for(let d of[-1,1]){let f=new Ve;[[.15,.45],[.223,.392],[.236,.301],[.215,.28],[.193,.368],[.127,.424]].forEach(([p,_],m)=>m?f.lineTo(d*p,_):f.moveTo(d*p,_)),f.closePath(),He(n,f,.003,-.046,1.111+.132,-.075,t.stamped,.001,4).rotateX(-Math.PI/2)}for(let d=0;d<13;d++){let f=-.5529999999999999+d*.025;It(n,.041,.005,.015,.259,1.111+.082,f,t.tin),It(n,.02,.007,.016,.275,1.111+.079,f,t.gold)}for(let d of[-.523,.522]){let f=Q(.608,.134,.035);He(n,f,.068,-.046,1.111+.003,-.075+d,t.edge,.005,8)}let c=Q(.632,1.162,.042);for(let d of[-.347,0,.347])Oe(c,.158,0,d);He(n,c,.029,-.046,1.111-.033,-.075,t.edge,.003,8).rotation.x=-Math.PI/2;let h=Vs(.144,.012,7);for(let[d,f]of[-.347,0,.347].entries()){let p=h.clone(),_=d===1;_&&p.rotateY(Math.PI),lc(n,t,{id:`gpu${d+1}`,x:-.046,y:1.111-.052,z:-.075+f,axis:"down",radius:.144,depth:.012,blade:p,rate:_?-1.1:1.1})}h.dispose();let u=Q(1.163,.15,.042);for(let d of[-.341,0,.342])Ge(u,.263,.048,.018,d,-.004);Tn(n,u,.026,-.367,1.111+.034,-.075,t.edge,.004,8),Tn(n,Q(.524,.01,.005),.004,-.384,1.111+.092,-.075-.172,t.diffuser,.001,5);for(let d of[-.496,.479])Jn(n,-.387,1.111+.067,-.075+d,.01,t.tin,t.dark);for(let d=0;d<6;d++)It(n,.029,.006,.044,.253,1.111+.091,-.075-.349+d*.057,t.gold)}function ly(n,t){let s=Q(.641,.609,.037);Oe(s,.28);for(let a of[-.276,.276])for(let l of[-.26,.26])Oe(s,.014,a,l);He(n,s,.053,-.13,1.837,-.711,t.trim,.002,16);let r=new Ht(new Ai(.291,.011,10,64),t.accent);r.position.set(-.13,1.837,-.674),n.add(r),lc(n,t,{id:"rear",x:-.13,y:1.837,z:-.669,radius:.274,depth:.022,count:7,rate:1,color:t.caseBlade,trails:!0});for(let a of[.075,.13,.185,.238,.292]){let l=new Ht(new Ai(a,.0035,5,44),t.trim);l.position.set(-.13,1.837,-.793),n.add(l)}for(let a of[Math.PI/4,Math.PI*.75])It(n,.573,.01,.008,-.13,1.837,-.797,t.edge,.001).rotation.z=a;for(let a of[-.276,.276])for(let l of[-.26,.26]){let c=Wt(n,.013,.011,-.13+a,1.837+l,-.681,t.tin,16);c.rotation.x=Math.PI/2}En(n,[[-.13+.29,1.837-.254,-.705],[-.13+.251,1.837-.36,-.675],[.276,1.837-.398,-.623],[.356,1.837-.394,-.556]],.006,t.cableJacket,18,6),He(n,Q(.159,.807,.023),.05,.357,1.698,-.723,t.radiator,.004,8);for(let[a,l,c]of[[2.032,.09,.114],[1.895,.103,.112],[1.755,.126,.112],[1.595,.1,.103],[1.452,.106,.111]]){let h=Q(c,l,.011);Ge(h,c-.018,l-.02,.007,0,0),He(n,h,.028,.359,a,-.799,t.tin,0,4).rotation.y=Math.PI,He(n,Q(c-.022,l-.022,.005),.009,.359,a,-.782,t.dark,0,3).rotation.y=Math.PI,It(n,c*.68,.011,.012,.359,a-.012,-.794,a===1.755?t.trim:t.blue,.001)}for(let a=0;a<6;a++){let l=.663+a*.06,c=Q(.451,.045,.008);for(let h=0;h<5;h++)Ge(c,.062,.013,.003,-.16+h*.08,0);He(n,c,.011,-.132,l,-.796,t.radiator,0,2)}let o=Q(.065,.44,.016);for(let a=0;a<6;a++)Oe(o,.01,0,-.184+a*.06);He(n,o,.013,-.373,.847,-.76,t.stamped,0,6);for(let a=0;a<6;a++){let l=.663+a*.06;Wt(n,.013,.009,-.374,l,-.751,t.tin,16).rotateX(Math.PI/2),It(n,.016,.002,.001,-.374,l,-.745,t.dark).rotation.z=.5}}function cy(n,t){Ui(n,.646,.584,.03,.023,-.038,.118,-.354,t.edge,.005,6);for(let l of[-.355,.279])It(n,.014,.243,.579,l,.251,-.354,t.edge,.004);It(n,.641,.244,.024,-.038,.252,-.636,t.edge,.004),It(n,.575,.258,.082,-.038,.251,-.71,t.edge,.004);let e=Q(.577,.26,.022);Ge(e,.166,.102,.009,-.168,0),Ge(e,.061,.093,.009,-.036,.004);for(let l=0;l<3;l++)for(let c=0;c<4;c++)Ge(e,.037,.023,.006,.047+c*.055,-.052+l*.05);He(n,e,.015,-.037,.253,-.793,t.trim,0,3).rotation.y=Math.PI,It(n,.155,.091,.007,.131,.253,-.788,t.dark,.003);for(let[l,c]of[[.093,.255],[.166,.255],[.13,.28]])It(n,.009,.022,.013,l,c,-.797,t.tin,.001);It(n,.05,.078,.013,-.001,.257,-.795,t.dark,.005).rotation.x=.1;for(let l=0;l<7;l++)It(n,.204,.054,.012,-.042,.277,-.554+l*.061,t.trim,.001);let i=Q(.643,.579,.025);Oe(i,.19),He(n,i,.017,-.038,.38,-.354,t.radiator,.002,8).rotation.x=-Math.PI/2,lc(n,t,{id:"psu",x:-.038,y:.377,z:-.354,axis:"up",radius:.178,depth:.013,count:7,rate:.62}),Tn(n,Q(.481,.145,.015),.003,-.363,.277,-.361,t.trim,.001,6);for(let l of[-.574,-.149])for(let c of[.229,.324])Jn(n,-.368,c,l,.008,t.tin,t.dark);for(let l=0;l<14;l++)It(n,.003,.029,.009,-.367,.252,-.532+l*.027,t.dark,.001);It(n,.003,.006,.394,-.368,.301,-.358,t.radiator,.001);for(let l of[-.571,-.128])Jn(n,-.365,.18,l,.01,t.tin,t.dark);It(n,.52,.213,.037,-.035,.252,-.047,t.radiator,.005);for(let l of[-.208,-.089,.045,.177])for(let c of[.224,.294]){It(n,.088,.041,.014,l,c,-.023,t.dark,.002);for(let h=0;h<4;h++)It(n,.006,.003,.006,l+(h-1.5)*.015,c,-.014,t.trim)}for(let l of[.194,.31])Ui(n,.465,.36,.038,.055,.032,l,.395,t.radiator,.0045,6),It(n,.478,.046,.037,.031,l,.594,t.edge,.004),It(n,.041,.011,.014,.197,l,.615,t.diffuser,.002);let s=Q(1.406,.344,.019);Ge(s,.56,.189,.028,-.362,-.01);for(let l=0;l<13;l++)Ge(s,.01,.054,.004,-.033+l*.022,.068);Tn(n,s,.035,-.458,.32,0,t.radiator,0,4);let r=Q(.611,.235,.024);Ge(r,.559,.191,.026,0,0),Tn(n,r,.007,-.48,.31,-.362,t.trim,0,5);let o=Q(.891,1.415,.038);for(let l=0;l<13;l++)Ge(o,.018,.243,.008,-.336+l*.052,.345);Ge(o,.242,.124,.047,-.152,-.455),Ge(o,.138,.168,.046,.302,-.523),He(n,o,.032,-.004,.495,0,t.radiator,0,5).rotation.x=-Math.PI/2;for(let[l,c,h,u]of[[-.152,.455,.276,.151],[.302,.523,.166,.194]]){let d=Q(h,u,.047);Ge(d,h-.049,u-.048,.032,0,0),He(n,d,.014,l,.519,c,t.edge,.001,4).rotation.x=-Math.PI/2}for(let l of[-.653,.678])for(let c of[-.381,.374])Jn(n,c,.515,l,.012,t.tin,t.dark,"top");let a=Q(.741,.304,.026);Ge(a,.697,.261,.018,0,0),He(n,a,.01,-.025,.516,.345,t.stamped,0,6).rotateX(-Math.PI/2);for(let l of[.2,.492])for(let c of[-.328,.277])Jn(n,c,.522,l,.008,t.tin,t.dark,"top");for(let l of[-.433,.433])It(n,.015,.018,1.328,l,.486,0,t.coating,.003)}function hy(n,t){let e=t.edge,i=t.cableJacket;It(n,.088,.067,.113,.321,1.753,.547,t.edge,.007),It(n,.044,.036,.106,.273,1.752,.55,t.radiator,.005);for(let r=0;r<11;r++){let o=(r-5)*.0094;En(n,[[.27,1.751+o,.544],[.219,1.751+o,.593],[.166,1.672+o,.637],[.192,1.536+o,.665],[.349,1.473+o,.686]],.0055,r%3===0?i:e,15,5)}It(n,.03,.116,.023,.176,1.614,.65,t.radiator,.003),It(n,.139,.044,.083,-.22,1.159,.416,t.edge,.006),It(n,.138,.021,.063,-.218,1.187,.429,t.radiator,.003);for(let r=0;r<8;r++){let o=(r-3.5)*.014;En(n,[[-.219+o,1.172,.45],[-.272+o,1.109,.515],[-.267+o,.905,.565],[-.2+o,.703,.505],[-.151+o,.5,.456]],.007,r%3===0?i:e,19,6)}let s=It(n,.123,.028,.031,-.24,.826,.539,t.radiator,.004);s.rotation.x=-.31,It(n,.05,.04,.094,.338,2.146,-.464,t.edge,.004);for(let r=0;r<6;r++){let o=(r-2.5)*.013;En(n,[[.323,2.155,-.469+o],[.283,2.207,-.49+o],[.288,2.256,-.534+o],[.42,2.271,-.587+o]],.005,t.cableJacket,11,5)}for(let r=0;r<5;r++){let o=(r-2)*.01;En(n,[[.332,.648,.453+o],[.309,.605,.468+o],[.305,.552,.501+o],[.302,.505,.533+o]],.0047,t.edge,13,5)}}function uy(n,t){let e=Q(1.416,1.685,.042);for(let r of[-.536,-.2,.157,.504])Ge(e,.087,.193,.031,.615,r);Tn(n,e,.022,.441,1.381,-.014,t.coating,0,6);for(let r of[.845,1.181,1.538,1.885]){let o=Q(.108,.22,.036);Ge(o,.067,.161,.022,0,0),Tn(n,o,.018,.416,r,.601,t.gasket,.0015,7);for(let a of[-.015,.015])It(n,.007,.145,.012,.407,r,.601+a,t.soft).rotation.x=a*7}for(let r of[.584,2.242]){It(n,.043,.033,1.247,.415,r,-.022,t.stamped);for(let o of[-.55,-.24,.22,.56])Jn(n,.389,r,o,.009,t.tin,t.dark)}let i=-.322,s=.404;Ui(n,.154,.117,.022,.018,i,.524,s,t.stamped,.002,7),Ui(n,.122,.09,.017,.012,i,.538,s,t.gasket,.002,6),Ie(n,[[0,-.012],[.032,-.012],[.034,0],[.025,.009],[.023,.278],[.027,.286],[.027,.305],[.017,.309],[0,.309]],i,.552,s,t.coating,26),Wt(n,.015,.194,i,.944,s,t.satin,22),Ie(n,[[.015,-.013],[.032,-.013],[.036,-.008],[.036,.012],[.032,.017],[.016,.017]],i,.858,s,t.satin,28);for(let r=0;r<28;r++){let o=r*Math.PI/14;It(n,.004,.019,.005,i+Math.cos(o)*.036,.86,s+Math.sin(o)*.036,t.stamped).rotation.y=-o}Ui(n,.071,.06,.013,.01,i,1.042,s,t.stamped,.002,7),Ui(n,.065,.054,.012,.012,i,1.053,s,t.soft,.002,7);for(let r of[-.052,.052])Jn(n,i+r,.54,s,.008,t.tin,t.dark,"top");for(let r of[-1,1]){let o=Q(.085,2.13,.022);for(let a=0;a<8;a++)Ge(o,.023,.067,.01,0,-.906+a*.259);He(n,o,.019,r*.383,1.253,.73,t.coating,0,4),It(n,.025,2.07,.039,r*.421,1.253,.736,t.stamped,.003);for(let a of[.316,.942,1.572,2.196])It(n,.041,.036,.046,r*.391,a,.705,t.gasket,.005),Yo(n,.012,.011,r*.366,a,.705,t.satin,16)}}function dy(n,t){for(let e of[1.542,1.919]){let i=Q(.221,.371,.028);for(let s of[-.124,-.095,.095,.124])Oe(i,.013,-.042,s);He(n,i,.011,.218,e,-.19,t.satin,0,8).rotateX(-Math.PI/2);for(let s of[-.393,.012])En(n,[[.061,e,s],[.098,e+(e>1.7?.017:-.017),s],[.165,e,s],[.186,e,s+(s<0?.014:-.014)]],.0036,t.spring,16,7)}for(let e of[-.393,.012])for(let i of[-.087,-.029,.029,.087])It(n,.018,.008,.008,.118,1.731+i,e,t.stamped,.001);for(let e=0;e<10;e++)It(n,.014,.004,.006,.264,1.774,.506+e*.01,t.stamped,.001);It(n,.043,.011,.031,.292,1.797,.547,t.poly,.002),It(n,.019,.017,.027,.268,1.79,.547,t.poly,.003).rotation.z=.24;for(let e=0;e<8;e++)It(n,.008,.014,.025,-.269+e*.014,1.183,.466,t.stamped,.001);It(n,.041,.01,.045,-.226,1.2,.42,t.poly,.002).rotation.x=-.17;for(let[e,i,s,r]of[[.208,1.669,.628,.18],[.2,1.554,.656,-.35],[-.232,.767,.527,-.24]]){let o=Q(.128,.036,.01);for(let l=0;l<8;l++)Oe(o,.0042,-.049+l*.014,0);let a=He(n,o,.009,e,i,s,t.soft,0,4);a.rotation.z=r}for(let e of[-.515,-.327,-.138,.049,.236,.423]){let i=Q(.064,.031,.009);Oe(i,.006),Tn(n,i,.008,-.388,1.221,e,t.satin,0,5)}for(let e of[1.092,1.167])Tn(n,Q(1.024,.014,.006),.005,-.384,e,-.082,t.stamped,0,5)}function fy(n,t){for(let e of[.194,.31]){for(let s of[-.19,.253])It(n,.02,.059,.393,s,e,.399,t.stamped,.003),It(n,.017,.021,.318,s-.011,e-.02,.395,t.satin);let i=Q(.249,.038,.015);Ge(i,.202,.018,.008,0,0),He(n,i,.011,-.018,e,.62,t.poly,.002,8);for(let s of[-.142,.106])Wt(n,.015,.006,s,e,.626,t.satin,16).rotateX(Math.PI/2);He(n,Q(.06,.024,.007),.005,.183,e,.629,t.stamped,.001,5)}for(let[e,i]of[-.208,-.089,.045,.177].entries()){It(n,.075,.035,.042,i,.226,.008,t.poly,.003),It(n,.035,.008,.019,i,.247,.007,t.stamped,.002);for(let s=0;s<4;s++){let r=(s-1.5)*.014;En(n,[[i+r,.226,.028],[i+r,.224,.094],[i+r*.9,.213,.144],[.04+e*.066+r,.21+e*.013,.255],[.055+e*.055+r,.193+e*.018,.352]],.0042,s===3?t.cableJacket:t.soft,18,6)}}}function Wf(n,{edge:t,trim:e,dark:i,aluminum:s,portBlue:r,accent:o,fanBlade:a},l,c){let h=(d,f,p)=>new fn({color:d,metalness:f,roughness:p}),u={edge:t,trim:e,dark:i,blue:r,tin:s,accent:o,caseBlade:a,rotors:l,trails:c,pcbEdge:h(13624280,.28,.59),radiator:h(13035224,.4,.53),fin:h(15659766,.64,.48),nickel:h(16177346,.68,.45),diffuser:new fn({color:11132143,emissive:4890038,emissiveIntensity:.42,roughness:.43}),fan:h(14674161,.32,.53),gold:h(15784358,.56,.49),cableJacket:h(16241597,.14,.71),coating:h(14279146,.22,.64),stamped:h(14870767,.5,.49),satin:h(15922423,.67,.38),spring:h(15133938,.81,.33),poly:h(14210543,.13,.53),soft:h(12636127,.04,.77),gasket:h(14082025,.06,.78)};cy(n,u),ry(n,u),oy(n,u),ay(n,u),ly(n,u),hy(n,u),uy(n,u),dy(n,u),fy(n,u)}function cc(n,t,e,i,s,{shell:r,dark:o,metal:a,trim:l,portBlue:c}){let h=new he;h.position.set(e,i,s),h.scale.setScalar(t/2.64),n.add(h);let u=Q(2.43,1.331,.104);for(let x of[-1,1])u.holes.push(Q(.293,.066,.012,x*.967,-.401,new jt));Pt(h,u,.031,0,-.01,-.034,r,.003,10);let d=Q(1.525,.915,.139);d.holes.push(Q(1.371,.089,.028,0,.331,new jt)),Pt(h,d,.068,0,-.096,-.064,l,.009,9);let f=Q(1.412,.124,.049);for(let x=0;x<23;x++)f.holes.push(Q(.018,.065,.008,-.602+x*.0547,0,new jt));Pt(h,f,.012,0,.235,-.11,l,0,4).rotation.y=Math.PI,ht(h,1.318,.082,.005,0,.235,-.081,o,.003);let p=Q(1.28,.199,.031),_=[[-.463,.185,.094],[-.218,.139,.062],[.02,.149,.065],[.24,.094,.039],[.453,.122,.059]];for(let[x,S,E]of _)p.holes.push(Q(S,E,.007,x,0,new jt));let m=Pt(h,p,.018,0,-.472,-.075,o,0,4);m.rotation.x=Math.PI/2;for(let[x,[S,E,C]]of _.entries()){let v=Q(E,C,.008);v.holes.push(Q(E-.013,C-.012,.005,0,0,new jt)),Pt(h,v,.016,S,-.479,-.075,a,0,4).rotation.x=Math.PI/2,ht(h,E*.71,.007,C*.34,S,-.469,-.076,x===4?c:l,.001)}for(let[x,S]of[[-.17,-.065],[.17,-.065],[-.17,-.359],[.17,-.359]]){let E=Ie(h,[[.012,-.003],[.024,-.003],[.024,.003],[.011,.003],[.012,-.003]],x,S,-.113,a,20);E.rotation.x=-Math.PI/2,Wt(h,.01,.003,x,S,-.114,o,12).rotation.x=-Math.PI/2}let g=Q(.505,.362,.039);g.holes.push(Q(.474,.332,.032,0,0,new jt)),Pt(h,g,.005,0,-.209,-.112,o,0,7);for(let x of[-1,1]){let S=Q(.316,.083,.02);for(let E=0;E<8;E++)S.holes.push(Q(.021,.039,.008,(E-3.5)*.034,0,new jt));Pt(h,S,.011,x*.967,-.411,-.056,r,0,4),ht(h,.286,.051,.004,x*.967,-.411,-.037,o,.003);for(let E of[-.122,.122])Wt(h,.009,.003,x*.966+E,-.475,-.056,a,12).rotation.x=-Math.PI/2,ht(h,.012,.002,.002,x*.966+E,-.475,-.058,o).rotation.z=.44}Pt(h,Q(.061,.039,.006),.002,.672,-.333,-.116,o,0,4);let y=Q(.069,.068,.02);y.holes.push(Q(.047,.048,.016,0,0,new jt)),Pt(h,y,.005,.57,-.41,-.117,r,0,7);let b=Ie(h,[[0,0],[.022,0],[.022,.011],[.015,.018],[0,.018]],.57,-.41,-.113,a,18);return b.rotation.x=-Math.PI/2,pn(h),h}var Ni=[[-.23,.055,.044,.003],[-.214,.097,.061,.002],[-.181,.121,.079,.001],[-.139,.132,.098,0],[-.093,.134,.116,.002],[-.045,.135,.128,.005],[.012,.145,.139,.008],[.066,.147,.14,.007],[.123,.139,.125,.003],[.174,.117,.103,-.001],[.212,.083,.071,-.004],[.237,.029,.039,-.006],[.241,.006,.031,-.006]],Xf=Ni.map((n,t)=>n.slice(1).map((e,i)=>{let s=Ni[t-1],r=Ni[t+1];if(!s)return(r[i+1]-e)/(r[0]-n[0]);if(!r)return(e-s[i+1])/(n[0]-s[0]);let o=n[0]-s[0],a=r[0]-n[0],l=(e-s[i+1])/o,c=(r[i+1]-e)/a;if(l*c<=0)return 0;let h=2*a+o,u=a+2*o;return(h+u)/(h/l+u/c)}));function ys(n){let t=Ni.findIndex(l=>l[0]>=n);if(t<=0)return t===0?Ni[0]:Ni.at(-1);let e=Ni[t-1],i=Ni[t],s=i[0]-e[0],r=(n-e[0])/s,o=r*r,a=o*r;return[n,...e.slice(1).map((l,c)=>(2*a-3*o+1)*l+(a-2*o+r)*s*Xf[t-1][c]+(-2*a+3*o)*i[c+1]+(a-o)*s*Xf[t][c])]}function uc(n,t){let[,e,i,s]=ys(n),r=ke.clamp((t-s)/e,-1,1);return .031+(i-.031)*Math.sqrt(1-r*r)+.008*r*Math.sqrt(1-r*r)}function hc(n,t,e,i,s,r,o){let a=[],l=[],c=[];for(let d=0;d<=s;d++){let f=ke.lerp(t,e,d/s),[,p,,_]=ys(f),[m,g]=i(f,p);for(let y=0;y<=r;y++){let b=(1-Math.cos(Math.PI*y/r))/2,x=ke.lerp(m,g,b)+_;if(a.push(x,uc(f,x),f),l.push(y/r,d/s),d<s&&y<r){let S=d*(r+1)+y;c.push(S,S+r+1,S+1,S+1,S+r+1,S+r+2)}}}let h=new Pe;h.setAttribute("position",new Kt(a,3)),h.setAttribute("uv",new Kt(l,2)),h.setIndex(c),h.computeVertexNormals();let u=new Ht(h,o);return n.add(u),u}function qf(n=1){let t=new Ve,e=Array.from({length:43},(i,s)=>ys(ke.lerp(Ni[0][0],Ni.at(-1)[0],s/42)));for(let i of[1,-1]){let s=i===1?e:[...e].reverse();for(let[r,[o,a,,l]]of s.entries()){let c=(l+i*a)*n;!r&&i===1?t.moveTo(c,-o*n):t.lineTo(c,-o*n)}}return t.closePath(),t}function su(n,t,e,i){return En(n,t,e,i,22,7)}function Yf(n,t,e,{edge:i,keys:s,dark:r,aluminum:o,trim:a,lens:l,accent:c}){let h=new he;h.position.set(t,0,e),n.add(h);let u=new fn({color:9148838,metalness:.13,roughness:.57}),d=new fn({color:7636887,metalness:.18,roughness:.48}),f=new fn({color:3556433,roughness:.84}),p=new fn({color:10266799,roughness:.48});Pt(h,qf(.98),.017,0,.013,0,i,.003,4).rotation.x=-Math.PI/2,Pt(h,qf(1),.01,0,.027,0,f,.002,4).rotation.x=-Math.PI/2;let _=w=>.006+.018*Math.exp(-((w+.126)**2)/.0015);hc(h,-.038,.24,(w,A)=>[-A,A],30,24,u),hc(h,-.227,-.041,(w,A)=>[-A,-_(w)],26,17,d),hc(h,-.227,-.041,(w,A)=>[_(w),A],26,17,d);let m=hc(h,-.228,-.033,(w,A)=>[-A*.97,A*.97],24,18,r);m.position.y=-.006;for(let w of[-1,1]){let A=[-.219,-.177,-.105,-.059,.012,.078,.148,.208,.232].map(U=>{let[,P,,I]=ys(U);return[I+w*(P-.001),.032,U]});su(h,A,.0017,a);let L=[-.226,-.188,-.146,-.119,-.085,-.045].map(U=>{let P=ys(U)[3]+w*_(U);return[P,uc(U,P)-.001,U]});su(h,L,.0016,i)}let g=-.128,y=.089,b=.027,x=Ie(h,[[.008,-.019],[.021,-.019],[.026,-.014],[.027,-.011],[.027,.011],[.026,.014],[.021,.019],[.008,.019]],0,y,g,o,48);x.rotation.z=Math.PI/2,Wt(h,.024,.022,0,y,g,s,48).rotation.z=Math.PI/2;for(let w=0;w<34;w++){let A=w*Math.PI*2/34,L=ht(h,.02,.0018,.00185,0,y+Math.cos(A)*b,g+Math.sin(A)*b,a);L.rotation.x=A}let S=uc(-.023,0)+.0015;vt(h,.025,.019,.008,.004,0,S,-.023,i,.001,7),Wt(h,.0032,.002,0,uc(.003,0)+.001,.003,c,12);for(let w=0;w<9;w++){let A=-.033+w*.019,L=ys(A)[1],U=ys(A)[3],P=U-L+.001;su(h,[[P,.037,A-.003],[P-.002,.049,A],[P+.001,.059,A+.006]],.0015,a)}for(let[w,A]of[[-.101,.12],[-.047,.03]]){let[,L,,U]=ys(w),P=Pt(h,Q(.044,.014,.006),.006,U-L-.001,.059,w,f,.002,7);P.rotation.y=-Math.PI/2,P.rotation.z=A}let E=Q(.112,.028,.011);E.holes.push(Q(.054,.019,.008,0,.002,new jt)),Pt(h,E,.006,.003,.038,-.228,f,.001,7).rotation.y=Math.PI;let C=Q(.057,.021,.009);C.holes.push(Q(.041,.013,.006,0,0,new jt)),Pt(h,C,.007,.003,.04,-.231,a,0,7).rotation.y=Math.PI,Pt(h,Q(.041,.013,.006),.003,.003,.04,-.226,r,0,7).rotation.y=Math.PI,ht(h,.029,.003,.006,.003,.04,-.232,s,.001);for(let w of[-1,1])for(let[A,L,U]of[[-.148,.064,.089],[.137,.071,.097]]){let P=vt(h,L,U,.029,.004,w*.066,.004,A,p,.001,9);P.rotation.y=w*(A<0?.13:-.17)}let v=Q(.071,.08,.026);return v.holes.push(Q(.025,.034,.009,0,0,new jt)),Pt(h,v,.004,0,.005,.022,r,0,7).rotation.x=-Math.PI/2,Wt(h,.011,.004,0,.004,.022,l,24),vt(h,.03,.055,.011,.003,-.063,.005,-.052,a,0,7),vt(h,.016,.027,.007,.004,-.063,.003,-.056,i,.001,6),Wt(h,.008,.004,.061,.005,-.051,f,16),pn(h),h}var Zf={type:"change"},ou={type:"start"},$f={type:"end"},dc=new ss,Jf=new Wn,py=Math.cos(70*ke.DEG2RAD),rn=new D,kn=2*Math.PI,Ae={NONE:-1,ROTATE:0,DOLLY:1,PAN:2,TOUCH_ROTATE:3,TOUCH_PAN:4,TOUCH_DOLLY_PAN:5,TOUCH_DOLLY_ROTATE:6},ru=1e-6,fc=class extends Po{constructor(t,e=null){super(t,e),this.state=Ae.NONE,this.target=new D,this.cursor=new D,this.minDistance=0,this.maxDistance=1/0,this.minZoom=0,this.maxZoom=1/0,this.minTargetRadius=0,this.maxTargetRadius=1/0,this.minPolarAngle=0,this.maxPolarAngle=Math.PI,this.minAzimuthAngle=-1/0,this.maxAzimuthAngle=1/0,this.enableDamping=!1,this.dampingFactor=.05,this.enableZoom=!0,this.zoomSpeed=1,this.enableRotate=!0,this.rotateSpeed=1,this.keyRotateSpeed=1,this.enablePan=!0,this.panSpeed=1,this.screenSpacePanning=!0,this.keyPanSpeed=7,this.zoomToCursor=!1,this.autoRotate=!1,this.autoRotateSpeed=2,this.keys={LEFT:"ArrowLeft",UP:"ArrowUp",RIGHT:"ArrowRight",BOTTOM:"ArrowDown"},this.mouseButtons={LEFT:fs.ROTATE,MIDDLE:fs.DOLLY,RIGHT:fs.PAN},this.touches={ONE:ps.ROTATE,TWO:ps.DOLLY_PAN},this.target0=this.target.clone(),this.position0=this.object.position.clone(),this.zoom0=this.object.zoom,this._cursorStyle="auto",this._domElementKeyEvents=null,this._lastPosition=new D,this._lastQuaternion=new Mn,this._lastTargetPosition=new D,this._quat=new Mn().setFromUnitVectors(t.up,new D(0,1,0)),this._quatInverse=this._quat.clone().invert(),this._spherical=new ds,this._sphericalDelta=new ds,this._scale=1,this._panOffset=new D,this._rotateStart=new at,this._rotateEnd=new at,this._rotateDelta=new at,this._panStart=new at,this._panEnd=new at,this._panDelta=new at,this._dollyStart=new at,this._dollyEnd=new at,this._dollyDelta=new at,this._dollyDirection=new D,this._mouse=new at,this._performCursorZoom=!1,this._pointers=[],this._pointerPositions={},this._controlActive=!1,this._onPointerMove=gy.bind(this),this._onPointerDown=my.bind(this),this._onPointerUp=_y.bind(this),this._onContextMenu=Ey.bind(this),this._onMouseWheel=vy.bind(this),this._onKeyDown=My.bind(this),this._onTouchStart=Sy.bind(this),this._onTouchMove=by.bind(this),this._onMouseDown=xy.bind(this),this._onMouseMove=yy.bind(this),this._interceptControlDown=Ty.bind(this),this._interceptControlUp=wy.bind(this),this.domElement!==null&&this.connect(this.domElement),this.update()}set cursorStyle(t){this._cursorStyle=t,t==="grab"?this.domElement.style.cursor="grab":this.domElement.style.cursor="auto"}get cursorStyle(){return this._cursorStyle}connect(t){super.connect(t),this.domElement.addEventListener("pointerdown",this._onPointerDown),this.domElement.addEventListener("pointercancel",this._onPointerUp),this.domElement.addEventListener("contextmenu",this._onContextMenu),this.domElement.addEventListener("wheel",this._onMouseWheel,{passive:!1}),this.domElement.getRootNode().addEventListener("keydown",this._interceptControlDown,{passive:!0,capture:!0}),this.domElement.style.touchAction="none"}disconnect(){this.state=Ae.NONE,this.domElement.removeEventListener("pointerdown",this._onPointerDown),this.domElement.ownerDocument.removeEventListener("pointermove",this._onPointerMove),this.domElement.ownerDocument.removeEventListener("pointerup",this._onPointerUp),this.domElement.removeEventListener("pointercancel",this._onPointerUp),this.domElement.removeEventListener("wheel",this._onMouseWheel),this.domElement.removeEventListener("contextmenu",this._onContextMenu),this.stopListenToKeyEvents();let t=this.domElement.getRootNode();t.removeEventListener("keydown",this._interceptControlDown,{capture:!0}),t.removeEventListener("keyup",this._interceptControlUp,{capture:!0}),this._controlActive=!1,this._pointers.length=0,this._pointerPositions={},this.domElement.style.touchAction="",this.domElement.style.cursor="auto"}dispose(){this.disconnect()}getPolarAngle(){return this._spherical.phi}getAzimuthalAngle(){return this._spherical.theta}getDistance(){return this.object.position.distanceTo(this.target)}listenToKeyEvents(t){t.addEventListener("keydown",this._onKeyDown),this._domElementKeyEvents=t}stopListenToKeyEvents(){this._domElementKeyEvents!==null&&(this._domElementKeyEvents.removeEventListener("keydown",this._onKeyDown),this._domElementKeyEvents=null)}saveState(){this.target0.copy(this.target),this.position0.copy(this.object.position),this.zoom0=this.object.zoom}reset(){this.target.copy(this.target0),this.object.position.copy(this.position0),this.object.zoom=this.zoom0,this.object.updateProjectionMatrix(),this.dispatchEvent(Zf),this.update(),this.state=Ae.NONE}pan(t,e){this._pan(t,e),this.update()}dollyIn(t){this._dollyIn(t),this.update()}dollyOut(t){this._dollyOut(t),this.update()}rotateLeft(t){this._rotateLeft(t),this.update()}rotateUp(t){this._rotateUp(t),this.update()}update(t=null){let e=this.object.position;rn.copy(e).sub(this.target),rn.applyQuaternion(this._quat),this._spherical.setFromVector3(rn),this.autoRotate&&this.state===Ae.NONE&&this._rotateLeft(this._getAutoRotationAngle(t)),this.enableDamping?(this._spherical.theta+=this._sphericalDelta.theta*this.dampingFactor,this._spherical.phi+=this._sphericalDelta.phi*this.dampingFactor):(this._spherical.theta+=this._sphericalDelta.theta,this._spherical.phi+=this._sphericalDelta.phi);let i=this.minAzimuthAngle,s=this.maxAzimuthAngle;isFinite(i)&&isFinite(s)&&(i<-Math.PI?i+=kn:i>Math.PI&&(i-=kn),s<-Math.PI?s+=kn:s>Math.PI&&(s-=kn),i<=s?this._spherical.theta=Math.max(i,Math.min(s,this._spherical.theta)):this._spherical.theta=this._spherical.theta>(i+s)/2?Math.max(i,this._spherical.theta):Math.min(s,this._spherical.theta)),this._spherical.phi=Math.max(this.minPolarAngle,Math.min(this.maxPolarAngle,this._spherical.phi)),this._spherical.makeSafe(),this.enableDamping===!0?this.target.addScaledVector(this._panOffset,this.dampingFactor):this.target.add(this._panOffset),this.target.sub(this.cursor),this.target.clampLength(this.minTargetRadius,this.maxTargetRadius),this.target.add(this.cursor);let r=!1;if(this.zoomToCursor&&this._performCursorZoom||this.object.isOrthographicCamera)this._spherical.radius=this._clampDistance(this._spherical.radius);else{let o=this._spherical.radius;this._spherical.radius=this._clampDistance(this._spherical.radius*this._scale),r=o!=this._spherical.radius}if(rn.setFromSpherical(this._spherical),rn.applyQuaternion(this._quatInverse),e.copy(this.target).add(rn),this.object.lookAt(this.target),this.enableDamping===!0?(this._sphericalDelta.theta*=1-this.dampingFactor,this._sphericalDelta.phi*=1-this.dampingFactor,this._panOffset.multiplyScalar(1-this.dampingFactor)):(this._sphericalDelta.set(0,0,0),this._panOffset.set(0,0,0)),this.zoomToCursor&&this._performCursorZoom){let o=null;if(this.object.isPerspectiveCamera){let a=rn.length();o=this._clampDistance(a*this._scale);let l=a-o;this.object.position.addScaledVector(this._dollyDirection,l),this.object.updateMatrixWorld(),r=!!l}else if(this.object.isOrthographicCamera){let a=new D(this._mouse.x,this._mouse.y,0);a.unproject(this.object);let l=this.object.zoom;this.object.zoom=Math.max(this.minZoom,Math.min(this.maxZoom,this.object.zoom/this._scale)),this.object.updateProjectionMatrix(),r=l!==this.object.zoom;let c=new D(this._mouse.x,this._mouse.y,0);c.unproject(this.object),this.object.position.sub(c).add(a),this.object.updateMatrixWorld(),o=rn.length()}else console.warn("WARNING: OrbitControls.js encountered an unknown camera type - zoom to cursor disabled."),this.zoomToCursor=!1;o!==null&&(this.screenSpacePanning?this.target.set(0,0,-1).transformDirection(this.object.matrix).multiplyScalar(o).add(this.object.position):(dc.origin.copy(this.object.position),dc.direction.set(0,0,-1).transformDirection(this.object.matrix),Math.abs(this.object.up.dot(dc.direction))<py?this.object.lookAt(this.target):(Jf.setFromNormalAndCoplanarPoint(this.object.up,this.target),dc.intersectPlane(Jf,this.target))))}else if(this.object.isOrthographicCamera){let o=this.object.zoom;this.object.zoom=Math.max(this.minZoom,Math.min(this.maxZoom,this.object.zoom/this._scale)),o!==this.object.zoom&&(this.object.updateProjectionMatrix(),r=!0)}return this._scale=1,this._performCursorZoom=!1,r||this._lastPosition.distanceToSquared(this.object.position)>ru||8*(1-this._lastQuaternion.dot(this.object.quaternion))>ru||this._lastTargetPosition.distanceToSquared(this.target)>ru?(this.dispatchEvent(Zf),this._lastPosition.copy(this.object.position),this._lastQuaternion.copy(this.object.quaternion),this._lastTargetPosition.copy(this.target),!0):!1}_getAutoRotationAngle(t){return t!==null?kn/60*this.autoRotateSpeed*t:kn/60/60*this.autoRotateSpeed}_getZoomScale(t){let e=Math.abs(t*.01);return Math.pow(.95,this.zoomSpeed*e)}_rotateLeft(t){this._sphericalDelta.theta-=t}_rotateUp(t){this._sphericalDelta.phi-=t}_panLeft(t,e){rn.setFromMatrixColumn(e,0),rn.multiplyScalar(-t),this._panOffset.add(rn)}_panUp(t,e){this.screenSpacePanning===!0?rn.setFromMatrixColumn(e,1):(rn.setFromMatrixColumn(e,0),rn.crossVectors(this.object.up,rn)),rn.multiplyScalar(t),this._panOffset.add(rn)}_pan(t,e){let i=this.domElement;if(this.object.isPerspectiveCamera){let s=this.object.position;rn.copy(s).sub(this.target);let r=rn.length();r*=Math.tan(this.object.fov/2*Math.PI/180),this._panLeft(2*t*r/i.clientHeight,this.object.matrix),this._panUp(2*e*r/i.clientHeight,this.object.matrix)}else this.object.isOrthographicCamera?(this._panLeft(t*(this.object.right-this.object.left)/this.object.zoom/i.clientWidth,this.object.matrix),this._panUp(e*(this.object.top-this.object.bottom)/this.object.zoom/i.clientHeight,this.object.matrix)):(console.warn("WARNING: OrbitControls.js encountered an unknown camera type - pan disabled."),this.enablePan=!1)}_dollyOut(t){this.object.isPerspectiveCamera||this.object.isOrthographicCamera?this._scale/=t:(console.warn("WARNING: OrbitControls.js encountered an unknown camera type - dolly/zoom disabled."),this.enableZoom=!1)}_dollyIn(t){this.object.isPerspectiveCamera||this.object.isOrthographicCamera?this._scale*=t:(console.warn("WARNING: OrbitControls.js encountered an unknown camera type - dolly/zoom disabled."),this.enableZoom=!1)}_updateZoomParameters(t,e){if(!this.zoomToCursor)return;this._performCursorZoom=!0;let i=this.domElement.getBoundingClientRect(),s=t-i.left,r=e-i.top,o=i.width,a=i.height;this._mouse.x=s/o*2-1,this._mouse.y=-(r/a)*2+1,this._dollyDirection.set(this._mouse.x,this._mouse.y,1).unproject(this.object).sub(this.object.position).normalize()}_clampDistance(t){return Math.max(this.minDistance,Math.min(this.maxDistance,t))}_handleMouseDownRotate(t){this._rotateStart.set(t.clientX,t.clientY)}_handleMouseDownDolly(t){this._updateZoomParameters(t.clientX,t.clientX),this._dollyStart.set(t.clientX,t.clientY)}_handleMouseDownPan(t){this._panStart.set(t.clientX,t.clientY)}_handleMouseMoveRotate(t){this._rotateEnd.set(t.clientX,t.clientY),this._rotateDelta.subVectors(this._rotateEnd,this._rotateStart).multiplyScalar(this.rotateSpeed);let e=this.domElement;this._rotateLeft(kn*this._rotateDelta.x/e.clientHeight),this._rotateUp(kn*this._rotateDelta.y/e.clientHeight),this._rotateStart.copy(this._rotateEnd),this.update()}_handleMouseMoveDolly(t){this._dollyEnd.set(t.clientX,t.clientY),this._dollyDelta.subVectors(this._dollyEnd,this._dollyStart),this._dollyDelta.y>0?this._dollyOut(this._getZoomScale(this._dollyDelta.y)):this._dollyDelta.y<0&&this._dollyIn(this._getZoomScale(this._dollyDelta.y)),this._dollyStart.copy(this._dollyEnd),this.update()}_handleMouseMovePan(t){this._panEnd.set(t.clientX,t.clientY),this._panDelta.subVectors(this._panEnd,this._panStart).multiplyScalar(this.panSpeed),this._pan(this._panDelta.x,this._panDelta.y),this._panStart.copy(this._panEnd),this.update()}_handleMouseWheel(t){this._updateZoomParameters(t.clientX,t.clientY),t.deltaY<0?this._dollyIn(this._getZoomScale(t.deltaY)):t.deltaY>0&&this._dollyOut(this._getZoomScale(t.deltaY)),this.update()}_handleKeyDown(t){let e=!1;switch(t.code){case this.keys.UP:t.ctrlKey||t.metaKey||t.shiftKey?this.enableRotate&&this._rotateUp(kn*this.keyRotateSpeed/this.domElement.clientHeight):this.enablePan&&this._pan(0,this.keyPanSpeed),e=!0;break;case this.keys.BOTTOM:t.ctrlKey||t.metaKey||t.shiftKey?this.enableRotate&&this._rotateUp(-kn*this.keyRotateSpeed/this.domElement.clientHeight):this.enablePan&&this._pan(0,-this.keyPanSpeed),e=!0;break;case this.keys.LEFT:t.ctrlKey||t.metaKey||t.shiftKey?this.enableRotate&&this._rotateLeft(kn*this.keyRotateSpeed/this.domElement.clientHeight):this.enablePan&&this._pan(this.keyPanSpeed,0),e=!0;break;case this.keys.RIGHT:t.ctrlKey||t.metaKey||t.shiftKey?this.enableRotate&&this._rotateLeft(-kn*this.keyRotateSpeed/this.domElement.clientHeight):this.enablePan&&this._pan(-this.keyPanSpeed,0),e=!0;break}e&&(t.preventDefault(),this.update())}_handleTouchStartRotate(t){if(this._pointers.length===1)this._rotateStart.set(t.pageX,t.pageY);else{let e=this._getSecondPointerPosition(t),i=.5*(t.pageX+e.x),s=.5*(t.pageY+e.y);this._rotateStart.set(i,s)}}_handleTouchStartPan(t){if(this._pointers.length===1)this._panStart.set(t.pageX,t.pageY);else{let e=this._getSecondPointerPosition(t),i=.5*(t.pageX+e.x),s=.5*(t.pageY+e.y);this._panStart.set(i,s)}}_handleTouchStartDolly(t){let e=this._getSecondPointerPosition(t),i=t.pageX-e.x,s=t.pageY-e.y,r=Math.sqrt(i*i+s*s);this._dollyStart.set(0,r)}_handleTouchStartDollyPan(t){this.enableZoom&&this._handleTouchStartDolly(t),this.enablePan&&this._handleTouchStartPan(t)}_handleTouchStartDollyRotate(t){this.enableZoom&&this._handleTouchStartDolly(t),this.enableRotate&&this._handleTouchStartRotate(t)}_handleTouchMoveRotate(t){if(this._pointers.length==1)this._rotateEnd.set(t.pageX,t.pageY);else{let i=this._getSecondPointerPosition(t),s=.5*(t.pageX+i.x),r=.5*(t.pageY+i.y);this._rotateEnd.set(s,r)}this._rotateDelta.subVectors(this._rotateEnd,this._rotateStart).multiplyScalar(this.rotateSpeed);let e=this.domElement;this._rotateLeft(kn*this._rotateDelta.x/e.clientHeight),this._rotateUp(kn*this._rotateDelta.y/e.clientHeight),this._rotateStart.copy(this._rotateEnd)}_handleTouchMovePan(t){if(this._pointers.length===1)this._panEnd.set(t.pageX,t.pageY);else{let e=this._getSecondPointerPosition(t),i=.5*(t.pageX+e.x),s=.5*(t.pageY+e.y);this._panEnd.set(i,s)}this._panDelta.subVectors(this._panEnd,this._panStart).multiplyScalar(this.panSpeed),this._pan(this._panDelta.x,this._panDelta.y),this._panStart.copy(this._panEnd)}_handleTouchMoveDolly(t){let e=this._getSecondPointerPosition(t),i=t.pageX-e.x,s=t.pageY-e.y,r=Math.sqrt(i*i+s*s);this._dollyEnd.set(0,r),this._dollyDelta.set(0,Math.pow(this._dollyEnd.y/this._dollyStart.y,this.zoomSpeed)),this._dollyOut(this._dollyDelta.y),this._dollyStart.copy(this._dollyEnd);let o=(t.pageX+e.x)*.5,a=(t.pageY+e.y)*.5;this._updateZoomParameters(o,a)}_handleTouchMoveDollyPan(t){this.enableZoom&&this._handleTouchMoveDolly(t),this.enablePan&&this._handleTouchMovePan(t)}_handleTouchMoveDollyRotate(t){this.enableZoom&&this._handleTouchMoveDolly(t),this.enableRotate&&this._handleTouchMoveRotate(t)}_addPointer(t){this._pointers.push(t.pointerId)}_removePointer(t){delete this._pointerPositions[t.pointerId];for(let e=0;e<this._pointers.length;e++)if(this._pointers[e]==t.pointerId){this._pointers.splice(e,1);return}}_isTrackingPointer(t){for(let e=0;e<this._pointers.length;e++)if(this._pointers[e]==t.pointerId)return!0;return!1}_trackPointer(t){let e=this._pointerPositions[t.pointerId];e===void 0&&(e=new at,this._pointerPositions[t.pointerId]=e),e.set(t.pageX,t.pageY)}_getSecondPointerPosition(t){let e=t.pointerId===this._pointers[0]?this._pointers[1]:this._pointers[0];return this._pointerPositions[e]}_customWheelEvent(t){let e=t.deltaMode,i={clientX:t.clientX,clientY:t.clientY,deltaY:t.deltaY};switch(e){case 1:i.deltaY*=16;break;case 2:i.deltaY*=100;break}return t.ctrlKey&&!this._controlActive&&(i.deltaY*=10),i}};function my(n){this.enabled!==!1&&(this._pointers.length===0&&(this.domElement.setPointerCapture(n.pointerId),this.domElement.ownerDocument.addEventListener("pointermove",this._onPointerMove),this.domElement.ownerDocument.addEventListener("pointerup",this._onPointerUp)),!this._isTrackingPointer(n)&&(this._addPointer(n),n.pointerType==="touch"?this._onTouchStart(n):this._onMouseDown(n),this._cursorStyle==="grab"&&(this.domElement.style.cursor="grabbing")))}function gy(n){this.enabled!==!1&&(n.pointerType==="touch"?this._onTouchMove(n):this._onMouseMove(n))}function _y(n){switch(this._removePointer(n),this._pointers.length){case 0:this.domElement.releasePointerCapture(n.pointerId),this.domElement.ownerDocument.removeEventListener("pointermove",this._onPointerMove),this.domElement.ownerDocument.removeEventListener("pointerup",this._onPointerUp),this.dispatchEvent($f),this.state=Ae.NONE,this._cursorStyle==="grab"&&(this.domElement.style.cursor="grab");break;case 1:let t=this._pointers[0],e=this._pointerPositions[t];this._onTouchStart({pointerId:t,pageX:e.x,pageY:e.y});break}}function xy(n){let t;switch(n.button){case 0:t=this.mouseButtons.LEFT;break;case 1:t=this.mouseButtons.MIDDLE;break;case 2:t=this.mouseButtons.RIGHT;break;default:t=-1}switch(t){case fs.DOLLY:if(this.enableZoom===!1)return;this._handleMouseDownDolly(n),this.state=Ae.DOLLY;break;case fs.ROTATE:if(n.ctrlKey||n.metaKey||n.shiftKey){if(this.enablePan===!1)return;this._handleMouseDownPan(n),this.state=Ae.PAN}else{if(this.enableRotate===!1)return;this._handleMouseDownRotate(n),this.state=Ae.ROTATE}break;case fs.PAN:if(n.ctrlKey||n.metaKey||n.shiftKey){if(this.enableRotate===!1)return;this._handleMouseDownRotate(n),this.state=Ae.ROTATE}else{if(this.enablePan===!1)return;this._handleMouseDownPan(n),this.state=Ae.PAN}break;default:this.state=Ae.NONE}this.state!==Ae.NONE&&this.dispatchEvent(ou)}function yy(n){switch(this.state){case Ae.ROTATE:if(this.enableRotate===!1)return;this._handleMouseMoveRotate(n);break;case Ae.DOLLY:if(this.enableZoom===!1)return;this._handleMouseMoveDolly(n);break;case Ae.PAN:if(this.enablePan===!1)return;this._handleMouseMovePan(n);break}}function vy(n){this.enabled===!1||this.enableZoom===!1||this.state!==Ae.NONE||(n.preventDefault(),this.dispatchEvent(ou),this._handleMouseWheel(this._customWheelEvent(n)),this.dispatchEvent($f))}function My(n){this.enabled!==!1&&this._handleKeyDown(n)}function Sy(n){switch(this._trackPointer(n),this._pointers.length){case 1:switch(this.touches.ONE){case ps.ROTATE:if(this.enableRotate===!1)return;this._handleTouchStartRotate(n),this.state=Ae.TOUCH_ROTATE;break;case ps.PAN:if(this.enablePan===!1)return;this._handleTouchStartPan(n),this.state=Ae.TOUCH_PAN;break;default:this.state=Ae.NONE}break;case 2:switch(this.touches.TWO){case ps.DOLLY_PAN:if(this.enableZoom===!1&&this.enablePan===!1)return;this._handleTouchStartDollyPan(n),this.state=Ae.TOUCH_DOLLY_PAN;break;case ps.DOLLY_ROTATE:if(this.enableZoom===!1&&this.enableRotate===!1)return;this._handleTouchStartDollyRotate(n),this.state=Ae.TOUCH_DOLLY_ROTATE;break;default:this.state=Ae.NONE}break;default:this.state=Ae.NONE}this.state!==Ae.NONE&&this.dispatchEvent(ou)}function by(n){switch(this._trackPointer(n),this.state){case Ae.TOUCH_ROTATE:if(this.enableRotate===!1)return;this._handleTouchMoveRotate(n),this.update();break;case Ae.TOUCH_PAN:if(this.enablePan===!1)return;this._handleTouchMovePan(n),this.update();break;case Ae.TOUCH_DOLLY_PAN:if(this.enableZoom===!1&&this.enablePan===!1)return;this._handleTouchMoveDollyPan(n),this.update();break;case Ae.TOUCH_DOLLY_ROTATE:if(this.enableZoom===!1&&this.enableRotate===!1)return;this._handleTouchMoveDollyRotate(n),this.update();break;default:this.state=Ae.NONE}}function Ey(n){this.enabled!==!1&&n.preventDefault()}function Ty(n){n.key==="Control"&&(this._controlActive=!0,this.domElement.getRootNode().addEventListener("keyup",this._interceptControlUp,{passive:!0,capture:!0}))}function wy(n){n.key==="Control"&&(this._controlActive=!1,this.domElement.getRootNode().removeEventListener("keyup",this._interceptControlUp,{passive:!0,capture:!0}))}var vs=null;function Kf(){if(vs)return vs;let n=new Uint8Array([28,28,138,255]);return vs=new Is(n,4,1,Nr),vs.minFilter=vs.magFilter=Ke,vs.generateMipmaps=!1,vs.needsUpdate=!0,vs}var Ay=n=>n.isMeshBasicMaterial||n.isLineBasicMaterial||n.isPointsMaterial||n.isShaderMaterial||n.isMeshToonMaterial;function Ye(n=15921128,t={}){return new Cr({color:n,gradientMap:Kf(),emissive:t.emissive??0,emissiveIntensity:t.emissiveIntensity??(t.emissive===void 0?0:1),map:t.map??null,side:t.side??di,transparent:t.transparent??!1,opacity:t.opacity??1})}function jf(n,t={}){let{keep:e=()=>!1}=t,i=new Map,s=r=>{if(!r||r.userData.toon||Ay(r)||e(r)||r.transparent&&r.opacity<.6)return r;let o=new Cr({color:r.color??16777215,gradientMap:Kf(),map:r.map??null,emissive:r.emissive??0,emissiveIntensity:r.emissiveIntensity??1,side:r.side??di,vertexColors:r.vertexColors??!1,transparent:r.transparent??!1,opacity:r.opacity??1,depthWrite:r.depthWrite,depthTest:r.depthTest,alphaTest:r.alphaTest});return o.userData={...r.userData,toon:!0},o};return n.traverse(r=>{if(!r.isMesh)return;let o=a=>(i.has(a)||i.set(a,s(a)),i.get(a));r.material=Array.isArray(r.material)?r.material.map(o):o(r.material)}),i}var Ry=[[0,1],[.45,.62],[.8,.14],[1,0]],au=null;function lu(n){if(!n&&au)return au;let t=document.createElement("canvas");t.width=t.height=256;let e=t.getContext("2d"),i=e.createRadialGradient(128,128,0,128,128,128);for(let[r,o]of n||Ry)i.addColorStop(r,`rgba(255,255,255,${o})`);e.fillStyle=i,e.fillRect(0,0,256,256);let s=new cn(t);return s.colorSpace=Te,n||(au=s),s}function Zo(n,t,e,i,s){let r=new Ht(new hn(n,t),new en({map:lu(s),color:e,transparent:!0,opacity:i,depthWrite:!1,toneMapped:!1}));return r.rotation.x=-Math.PI/2,r.renderOrder=-1,r}function cu(n,t,e,i,s){let r=Math.exp(-s*i),o=n.x-e.x,a=n.y-e.y,l=n.z-e.z,c=t.x+s*o,h=t.y+s*a,u=t.z+s*l;n.set(e.x+(o+c*i)*r,e.y+(a+h*i)*r,e.z+(l+u*i)*r),t.set((t.x-s*c*i)*r,(t.y-s*h*i)*r,(t.z-s*u*i)*r)}var hu=new Map;function De(n){return Ye(n)}function wn(n,t,e,i,s,r,o,a="#d8e8ed"){let l=document.createElement("canvas");l.width=256,l.height=96;let c=l.getContext("2d");c.fillStyle=a,c.font="600 58px Segoe UI, sans-serif",c.textAlign="center",c.textBaseline="middle",c.fillText(t,128,50,224);let h=new cn(l);h.colorSpace=Te;let u=new Ht(new hn(e,i),new en({map:h,transparent:!0,depthWrite:!1,toneMapped:!1}));u.rotation.x=-Math.PI/2,u.position.set(s,r,o),n.add(u)}function uu(n,t,e,i,s,r,o){let a=document.createElement("canvas");a.width=512,a.height=256,o(a.getContext("2d"));let l=new cn(a);l.colorSpace=Te,l.anisotropy=4;let c=new Ht(new hn(t,e),new en({map:l,transparent:!0,depthWrite:!1,toneMapped:!1}));c.rotation.x=-Math.PI/2,c.position.set(i,s,r),n.add(c)}function Cy(n,t,e,i){let s=new Ve;t.forEach(([o,a],l)=>l?s.lineTo(o,-a):s.moveTo(o,-a)),s.closePath();let r=new Ht(new os(s,{depth:e,bevelEnabled:!1}),i);return r.rotation.x=-Math.PI/2,r.position.y=-e/2,n.add(r),r}function Py(n,t,e,i,s,r,o){Ie(n,[[0,-.006],[s*.88,-.006],[s,-.002],[s,.004],[s*.76,.009],[0,.009]],t,e,i,r,22);for(let a of[.48,.48+Math.PI/2]){let l=ht(n,s*1.03,.0015,s*.2,t,e+.0093,i,o);l.rotation.y=a}}function Fi(n,t,e,i,s,r,o,a){for(let l=0;l<s;l++){let c=t+l*r;ht(n,.056,.029,.066,c,e,i,o,.004);for(let h of[-1,1])ht(n,.069,.01,.03,c,e-.011,i+h*.041,a,.002),ht(n,.056,.015,.012,c,e+.005,i+h*.032,a,.002)}}function mn(n,t,e,i,s){for(let r=1;r<t.length;r++){let[[o,a],[l,c]]=t.slice(r-1,r+1),h=l-o,u=c-a,d=ht(n,Math.hypot(h,u)+i,.0015,i,(o+l)/2,e,(a+c)/2,s);d.rotation.y=-Math.atan2(u,h)}}function gn(n,t,e,i,s,r,o){Wt(n,s,.002,t,e,i,r,12),Wt(n,s*.42,.002,t,e+.0015,i,o,10)}function Ms(n,t,e,i,s,r,o){Wt(n,s,.003,t,e,i,o,14),Ie(n,[[0,-.019],[s*.32,-.016],[s*.55,-.009],[s*.86,-.002],[s*.91,0],[0,0]],t,e,i,r,12)}function Iy(n,t,e,i,s,r,o){let a=new Ve;[[0,0],[.066,0],[.09,.022],[.112,.086],[.156,.103],[.207,.103],[.207,.119],[.15,.119],[.097,.099],[.075,.032],[.058,.015],[0,.015]].forEach(([c,h],u)=>u?a.lineTo(c*s,h):a.moveTo(c*s,h)),a.closePath();let l=Pt(n,a,r,t,e,i,o,.0013,3);return l.rotation.y=Math.PI/2,l}function Ly(n,t,e,i,s,r){Ie(n,[[.043,-.01],[.081,-.01],[.085,.002],[.078,.022],[.066,.026],[.056,.024],[.051,.012],[.043,.01],[.043,-.01]],t,e,i,s,36),Wt(n,.042,.008,t,e+.004,i,r,24),Wt(n,.017,.018,t,e+.013,i,s,20)}function Dy(n,t,e){let{metal:i,black:s,blue:r}=e,o=3.9,a=o*1.512/2.64,l=1.864,c=De(1383462,.3,.41),h=De(2568510,.14,.66),u=De(857379,.26,.27);Pt(n,Q(o,a,.057),.057,0,l,0,c,.007,13),Pt(n,Q(o-.045,a-.034,.042),.008,0,l,.036,u,.002,12);let d=o*2.578/2.64,f=d*9/16,p=new Ti(Q(d,f,.018),10),_=p.attributes.position,m=p.attributes.uv;for(let b=0;b<m.count;b++)m.setXY(b,_.getX(b)/d+.5,_.getY(b)/f+.5);let g=new Ht(p,new en({map:t||null,color:t?16777215:2379127,toneMapped:!1}));g.position.set(0,l+.013,.045),n.add(g),cc(n,o,0,l,0,{shell:h,dark:s,metal:i,trim:c,portBlue:r});let y=Q(.225,1.65,.049);y.holes.push(Q(.101,.269,.048,0,-.376,new jt)),Pt(n,y,.153,0,.94,-.214,i,.007,8),ht(n,.228,.405,.068,0,1.471,-.302,h,.021),ht(n,.444,.354,.096,0,1.706,-.201,c,.026),Wt(n,.065,.325,0,1.705,-.256,i,30).rotation.z=Math.PI/2,vt(n,1.48,.768,.113,.049,0,.087,-.135,c,.011,12),vt(n,1.34,.657,.092,.015,0,.048,-.135,s,.003,10);for(let b of[-.528,.528])vt(n,.118,.415,.049,.006,b,.039,-.133,h,.002,7);ht(n,.033,.006,.003,1.718,l-a/2+.016,.044,r,.001)}function Uy(n,t){let{pcb:e,metal:i,black:s,gold:r,traceInk:o,silk:a}=t,l=Q(2.59,1.65,.112);for(let h of[-1.08,1.08])for(let u of[-.603,.603])Oe(l,.057,h,u);Pt(n,l,.077,0,0,0,e,.005,10).rotation.x=-Math.PI/2;for(let h of[-1.08,1.08])for(let u of[-.603,.603])Ie(n,[[.057,0],[.083,0],[.083,.004],[.057,.004],[.057,0]],h,.041,u,r,26);for(let h of[-1,1])for(let u=0;u<4;u++){let d=-.449+u*.298,f=h*.59;vt(n,.143,.185,.018,.009,d,.047,f,r,.001,6),Iy(n,d,.052,f,h,.085,i);for(let p of[-.034,.034]){let _=new Ht(new wi(.017,10,6),i);_.scale.set(1.1,.41,1.65),_.position.set(d+p,.053,f+h*.021),n.add(_)}mn(n,[[d,f+h*.015],[d+(u-1.5)*.073,f+h*.14],[d+(u-1.5)*.073,f+h*.205]],.043,.016,o),gn(n,d+(u-1.5)*.073,.043,f+h*.205,.018,r,s)}vt(n,1.259,.846,.052,.116,0,.194,0,s,.018,12);let c=Q(1.145,.73,.059);Oe(c,.041,-.454,.243),Pt(n,c,.004,0,.274,0,De(2700097,.12,.66),0,12).rotation.x=-Math.PI/2,Wt(n,.03,.003,-.454,.269,-.243,s,24),wn(n,"SPI FLASH",.878,.202,.042,.279,.012,"#24503f"),wn(n,"SOIC  \u2022  8",.547,.093,.038,.279,.188,"#3d6b58"),Fi(n,-1.148,.063,-.246,3,.178,s,i),Fi(n,.72,.063,.316,3,.163,s,i);for(let h of[-.97,.969])for(let u of[-.32,-.16,.02,.18,.34])gn(n,h,.043,u,.013,i,s);for(let h of[-1,1])for(let u=0;u<3;u++){let d=-.387+u*.215;mn(n,[[h*.675,d],[h*.752,d],[h*.873,d+.084],[h*1.008,d+.084]],.044,.012,o),gn(n,h*.674,.044,d,.011,r,s)}for(let h of[-.501,.501])ht(n,.251,.002,.01,.82,.041,h,a);for(let[h,u]of[[-.866,.402],[.896,-.414]])for(let d=0;d<3;d++)Wt(n,.033,.003,h+(d-1)*.083,.044,u,r,16),Wt(n,.018,.002,h+(d-1)*.083,.047,u,i,14);for(let h of[-1,1])for(let u=0;u<4;u++){let d=-.449+u*.298,f=h*(.605+u%2*.082),p=d+(u-1.5)*.083;Ms(n,d,-.04,f,.026,i,r),mn(n,[[d,f],[p,f-h*.117],[p,f-h*.329],[p*.67,f-h*.397]],-.04,.009,o),Ms(n,p*.67,-.041,f-h*.397,.015,i,r)}for(let h of[-.84,.84]){vt(n,.212,.146,.018,.006,h,-.044,0,r,.001,5);for(let u of[-.039,.039])vt(n,.16,.023,.005,.004,h,-.048,u,i,0,5)}wn(n,"U1",.254,.103,-.785,.046,-.51,"#24503f"),wn(n,"TP",.207,.103,.877,.046,.52,"#24503f")}function Ny(n,t){let{pcb:e,metal:i,black:s,gold:r,traceInk:o,silk:a,blue:l}=t;vt(n,2.53,2.53,.134,.095,0,0,0,e,.008,13),vt(n,2.468,2.468,.117,.013,0,-.056,0,De(1389361,.16,.65),.003,11),vt(n,2.098,2.098,.134,.048,0,.08,0,s,.013,13),vt(n,1.385,1.225,.046,.057,0,.136,0,i,.008,12),vt(n,1.25,1.094,.047,.04,0,.186,0,l,.006,12),uu(n,1.147,.981,0,.214,0,p=>{p.fillStyle="rgba(20,44,74,.26)",p.strokeStyle="rgba(20,44,74,.40)",p.lineWidth=1.2;for(let _=0;_<4;_++)for(let m=0;m<6;m++){let g=51+m*60,y=35+_*44;p.strokeRect(g,y,52,36);for(let b=0;b<5;b++)for(let x=0;x<3;x++)p.fillRect(g+5+b*8,y+4+x*10,5,6)}p.lineWidth=.85;for(let _=0;_<7;_++)p.strokeRect(21+_*4,15+_*3,472-_*8,223-_*6),p.fillRect(97+_*43,214,36,5)});for(let p of[-.778,.778])Fi(n,-.899,.127,p,12,.163,s,i),ht(n,1.869,.002,.015,0,.109,p+Math.sign(p)*.128,a);for(let p of[-.97,.97])for(let _=0;_<9;_++)ht(n,.086,.019,.035,p,.121,-.625+_*.157,_%3?i:r,.003);for(let p of[-1,1])for(let _=0;_<21;_++){let m=(_-10)*.1;mn(n,[[m,p*1.23],[m,p*1.182],[m*.96,p*1.124]],.049,.009,o)}for(let p of[-1.123,1.123])for(let _=0;_<12;_++)gn(n,p,.054,-.89+_*.161,.012,r,s);let c=Q(1.449,1.286,.052);c.holes.push(Q(1.37,1.22,.039,0,0,new jt)),Pt(n,c,.012,0,.11,0,s,.001,8).rotation.x=-Math.PI/2;for(let p of[-1.122,1.122])for(let _ of[-1.122,1.122]){let m=Math.sign(p),g=Math.sign(_);ht(n,.104,.002,.012,p+m*.016,.053,_+g*.084,a),ht(n,.012,.002,.105,p+m*.074,.053,_+g*.038,a),gn(n,p,.053,_,.021,r,s)}let h=new wi(.031,9,5),u=[];for(let p=-14;p<=14;p++)for(let _=-14;_<=14;_++)Math.max(Math.abs(p),Math.abs(_))>=8&&Math.abs(p)+Math.abs(_)<27&&u.push([p*.079,_*.079]);let d=new rs(h,i,u.length),f=new pe;u.forEach(([p,_],m)=>d.setMatrixAt(m,f.makeTranslation(p,-.076,_))),n.add(d),wn(n,"NPU",.596,.165,0,.217,.03,"#173250")}function tp(n,t){let e=new Ve,i=(s,r,o)=>[s[0]+(r[0]-s[0])*o,s[1]+(r[1]-s[1])*o];for(let[s,r]of n.entries()){let o=n[(s+n.length-1)%n.length],a=n[(s+1)%n.length],l=i(r,o,Math.min(.36,t/Math.hypot(o[0]-r[0],o[1]-r[1]))),c=i(r,a,Math.min(.36,t/Math.hypot(a[0]-r[0],a[1]-r[1])));s?e.lineTo(...l):e.moveTo(...l),e.quadraticCurveTo(...r,...c)}return e.closePath(),e}function Qf(n=1){let t=[[-.825,-.863],[-.635,-.863],[-.594,-.822],[-.594,-.708],[-.335,-.708],[-.335,-.814],[.335,-.814],[.335,-.708],[.594,-.708],[.594,-.822],[.635,-.863],[.825,-.863]],e=[];for(let i=0;i<4;i++)for(let[s,r]of t){let o=i===0?[s,r]:i===1?[-r,s]:i===2?[-s,-r]:[r,-s];e.push(o.map(a=>a*n))}return tp(e,.016*n)}function Fy(n,t,e){let i=document.createElement("canvas");i.width=512,i.height=512;let s=i.getContext("2d"),r=s.createLinearGradient(0,0,0,512);r.addColorStop(0,"#c8cdd0"),r.addColorStop(.48,"#e3e6e7"),r.addColorStop(1,"#d0d5d9"),s.fillStyle=r,s.fillRect(0,0,512,512);let o=74516;for(let f=0;f<980;f++){o=Math.imul(o,1664525)+1013904223>>>0;let p=(o&511)-60,_=o>>>9&511,m=110+(o>>>18&383);s.fillStyle=f%3?"rgba(41,49,58,.045)":"rgba(255,255,255,.09)",s.fillRect(p,_,m,1)}let a=new Path2D("M18.324 9.137l1.559 1.56h2.556v2.557L24 14.814V9.137zM2 9.52l-2 4.96h1.309l.37-.982H3.9l.408.982h1.338L3.432 9.52zm4.209 0v4.955h1.238v-3.092l1.338 1.562h.188l1.338-1.556v3.091h1.238V9.52H10.47l-1.592 1.845L7.287 9.52zm6.283 0v4.96h2.057c1.979 0 2.88-1.046 2.88-2.472 0-1.36-.937-2.488-2.747-2.488zm1.237.91h.792c1.17 0 1.63.711 1.63 1.57 0 .728-.372 1.572-1.616 1.572h-.806zm-10.985.273l.791 1.932H2.008zm17.137.307l-1.604 1.603v2.25h2.246l1.604-1.607h-2.246z");s.fillStyle="#3b444b",s.save(),s.translate(158,183),s.scale(8.15,8.15),s.translate(0,-9.137),s.fill(a),s.restore(),s.font="600 53px Segoe UI, sans-serif",s.textAlign="center",s.textBaseline="middle",s.fillText("RYZEN",251,266,199),s.fillStyle="#535d65",s.font="15px monospace",s.textAlign="left",s.fillText("AM5  \u2022  LAND GRID ARRAY",105,340);for(let f=0;f<8;f++)for(let p=0;p<8;p++)(f===0||p===0||(f*13+p*17+f*p)%7<3)&&s.fillRect(357+p*4,326+f*4,2.7,2.7);let l=new Ti(t,10),c=l.attributes.position,h=l.attributes.uv;for(let f=0;f<h.count;f++)h.setXY(f,c.getX(f)/1.76+.5,c.getY(f)/1.76+.5);let u=new cn(i);u.colorSpace=Te,u.anisotropy=4;let d=new Ht(l,new fn({map:u,metalness:.49,roughness:.43}));d.rotation.x=-Math.PI/2,d.position.y=e,n.add(d)}function Oy(n,t,e){let{pcb:i,metal:s,black:r,gold:o,traceInk:a,silk:l}=e,c=t==="amd",h=c?2.025:1.93,u=c?2.025:2.17,d=h/2,f=u/2,p=tp([[-d,-f],[d,-f],[d,-.59],[d-.07,-.59],[d-.07,-.44],[d,-.44],[d,f],[-d,f],[-d,.44],[-d+.07,.44],[-d+.07,.59],[-d,.59]],.029);if(Pt(n,p,.077,0,0,0,i,.004,8).rotation.x=-Math.PI/2,Pt(n,p,.008,0,-.041,0,De(3560521,.29,.53),0,8).rotation.x=-Math.PI/2,c){let w=De(6451573,.57,.41),A=Qf(),L=Qf(.987);vt(n,1.305,1.305,.082,.03,0,.056,0,r,.005,10),Pt(n,A,.044,0,.102,0,w,.012,9).rotation.x=-Math.PI/2,Pt(n,L,.108,0,.167,0,s,.014,10).rotation.x=-Math.PI/2,Fy(n,L,.236);let U=De(9073756,.15,.61);for(let P of["x","z"])for(let I of[-1,1])for(let z of[-1,1])for(let H=0;H<3;H++){let X=z*.465+(H-1)*.064,rt=I*(.829+H%2*.029),J=P==="z"?X:rt,tt=P==="z"?rt:X;ht(n,P==="z"?.047:.066,.022,P==="z"?.066:.047,J,.061,tt,H%2?r:U,.003);for(let et of[-1,1])ht(n,P==="z"?.043:.015,.012,P==="z"?.015:.043,J+(P==="x"?et*.031:0),.058,tt+(P==="z"?et*.031:0),s,.001)}for(let P=0;P<10;P++)for(let I of[-1,1]){let z=-.862+P*.185;gn(n,z,.042,I*.954,.009,o,r),gn(n,I*.955,.042,z,.008,a,r)}}else{vt(n,h*.87,u*.89,.077,.031,0,.055,0,r,.006,11),vt(n,1.621,1.863,.158,.052,0,.102,0,s,.018,14),vt(n,1.512,1.756,.144,.104,0,.171,0,s,.032,14),wn(n,"PROCESSOR",.867,.163,0,.257,0,"#415467"),wn(n,"intel",.62,.19,0,.262,-.42,"#314253");for(let w of[-.779,.779])for(let A of[-.821,.821])gn(n,w,.058,A,.015,a,r)}let _=new Ve;_.moveTo(0,0),_.lineTo(.1,0),_.lineTo(0,.1),_.closePath(),Pt(n,_,.002,-h/2+.079,.044,u/2-.077,o).rotation.x=-Math.PI/2;let m=c?{count:44,pitchX:.043,pitchZ:.043,r:.0146}:{count:36,pitchX:.05,pitchZ:.056,r:.018},g=[],{count:y,pitchX:b,pitchZ:x,r:S}=m;for(let w=0;w<y;w++)for(let A=0;A<y;A++){let L=A-(y-1)/2,U=w-(y-1)/2;Math.max(Math.abs(L),Math.abs(U))<(c?6.5:6)||Math.abs(L)+Math.abs(U)>y-5||Math.abs(L)>y*.42&&Math.abs(U+Math.sign(L)*12)<2||g.push([L*b,U*x])}let E=new Ls(S,9).scale(1,.83,1).rotateX(Math.PI/2),C=new rs(E,o,g.length),v=new pe;g.forEach(([w,A],L)=>C.setMatrixAt(L,v.makeTranslation(w,-.047,A))),n.add(C);for(let w of[-.177,0,.177])for(let A=0;A<7;A++){let L=-.196+A*.065;ht(n,.087,.019,.034,w,-.053,L,A%2?r:a,.003);for(let U of[-1,1])ht(n,.015,.014,.036,w+U*.042,-.053,L,s,.001)}for(let w of[-1,1])for(let A=0;A<7;A++){let L=-.196+A*.065,U=w*.224;mn(n,[[U,L],[U+w*.021,L],[U+w*.036,L+(A<3?-.015:.015)]],-.047,.006,a),Ms(n,U+w*.036,-.048,L+(A<3?-.015:.015),.008,s,o)}for(let w of[-.111,.111])for(let A of[-.255,.255])ht(n,.056,.004,.02,w,-.048,A,l,.001),ht(n,.009,.004,.043,w+Math.sign(w)*.027,-.048,A,l,.001)}function By(n,t){let{pcb:e,metal:i,black:s,gold:r,traceInk:o,silk:a}=t,l=new Ve;l.moveTo(-1.05,-1.43),l.lineTo(-.17,-1.43),l.quadraticCurveTo(-.142,-1.28,0,-1.28),l.quadraticCurveTo(.142,-1.28,.17,-1.43),l.lineTo(1.05,-1.43),l.quadraticCurveTo(1.1,-1.43,1.1,-1.38);for(let[_,m]of[[1.1,1.43],[.502,1.43],[.502,1.211],[.355,1.211],[.355,1.43],[-1.1,1.43],[-1.1,-1.38]])l.lineTo(_,m);l.quadraticCurveTo(-1.1,-1.43,-1.05,-1.43),l.closePath();let c=Pt(n,l,.066,0,0,0,e,.003,13);c.rotation.x=Math.PI/2;for(let _ of[-1,1])for(let m=0;m<24;m++){let g=-1.001+m*.088;g>.322&&g<.536||(vt(n,.054,.197,.008,.003,g,_*.036,1.321,r,0,5),_===1&&mn(n,[[g,1.218],[g,1.141],[g*.94,1.09]],.035,.008,o))}let h=new Ve;h.moveTo(-.235,1.427),h.quadraticCurveTo(-.218,1.205,0,1.205),h.quadraticCurveTo(.218,1.205,.235,1.427),h.lineTo(.17,1.427),h.quadraticCurveTo(.143,1.274,0,1.274),h.quadraticCurveTo(-.143,1.274,-.17,1.427),h.closePath(),Pt(n,h,.003,0,.037,0,r,0,14).rotation.x=-Math.PI/2;let u=De(10266797,.58,.39),d=De(5400183,.61,.38);vt(n,1.904,1.481,.084,.026,0,.052,-.068,d,.006,12),vt(n,1.813,1.386,.079,.092,0,.109,-.066,u,.015,12);let f=Q(1.671,1.238,.061);f.holes.push(Q(1.588,1.155,.047,0,0,new jt)),Pt(n,f,.002,0,.171,-.066,i,0,10).rotation.x=-Math.PI/2;for(let _ of[-.712,.712]){Ly(n,_,.061,-1.039,r,s),gn(n,_*.68,.038,-.993,.018,i,s);for(let m of[-.903,-.797])ht(n,.052,.002,.01,_,.038,m,a);for(let m of[-.064,.064])for(let g of[-.058,.058])ht(n,.046,.009,.032,_+g,.04,-1.039+m,i,.002)}for(let _ of[.835,.976])Fi(n,-.847,.054,_,9,.211,s,i);for(let _ of[-1.024,1.024])for(let m=0;m<10;m++)gn(n,_,.036,-.658+m*.154,.015,i,s);for(let _=0;_<12;_++)gn(n,-.926+_*.163,.036,-.838,.01,r,s);wn(n,"MAIN",.278,.103,-.711,.039,-1.201,"#24503f"),wn(n,"AUX",.243,.103,.711,.039,-1.201,"#24503f");for(let _ of[-.685,.685])for(let m of[-.601,.46])Wt(n,.022,.002,_,.171,m,i,14);for(let _ of[-.918,.918])for(let m=0;m<5;m++){let g=-.647+m*.28;ht(n,.039,.036,.063,_,.052,g,d,.001),vt(n,.056,.064,.009,.005,_+Math.sign(_)*.015,.038,g,i,0,5)}for(let _ of[-.672,.672]){vt(n,.356,.574,.028,.052,_,-.062,.292,s,.005,7);for(let m=0;m<8;m++){let g=.046+m*.071,y=_+Math.sign(_)*.178;ht(n,.083,.01,.022,y,-.056,g,i,.001),mn(n,[[y,g],[y+Math.sign(_)*.057,g],[y+Math.sign(_)*.074,g+.02]],-.037,.007,o),Ms(n,y+Math.sign(_)*.074,-.037,g+.02,.011,i,r)}}let p=Q(.618,.451,.039);p.holes.push(Q(.559,.398,.029,0,0,new jt)),Pt(n,p,.008,0,-.039,-.493,i,0,8).rotation.x=Math.PI/2,uu(n,1.447,.754,0,.174,-.075,_=>{_.fillStyle="#313f48",_.font="600 44px Segoe UI",_.fillText("WIRELESS MODULE",34,65),_.font="25px monospace",_.fillText("M.2 2230  /  RF",35,115),_.strokeStyle="#697782",_.strokeRect(35,141,442,1),_.font="19px monospace",_.fillText("MAIN  \u2022  AUX",35,184);for(let m=0;m<31;m++){let g=m%5===0?4:1.5;_.fillRect(330+m*4,160,g,37+m%3*3)}})}function zy(n,t){let{black:e,metal:i,gold:s,pcb:r}=t,o=De(4082777,.39,.59),a=De(2436409,.15,.64),l=De(3425364,.11,.55),c=De(5070956,.06,.76),h=Q(3.69,1.97,.119);for(let u of[-1.697,1.697])for(let d of[-.78,.78])Oe(h,.057,u,d);Pt(n,h,.078,0,-.016,0,e,.009,11).rotation.x=-Math.PI/2;for(let u of[-1.077,0,1.077]){vt(n,1.034,1.643,.147,.095,u,.072,.108,a,.019,12),vt(n,1.001,1.572,.143,.089,u,.118,.105,l,.019,12),vt(n,.903,1.43,.093,.005,u,.184,.115,o,.002,12);for(let d of[-.585,.77])vt(n,.896,.049,.014,.005,u,.184,d,a,.002,6);for(let d of[-.112,.112])vt(n,.138,.133,.016,.011,u+d,.142,-.71,i,.002,6);for(let[d,f,p]of[[u-.385,-.488,-.22],[u+.382,.689,-.25]]){let _=vt(n,.052,.119,.008,.003,d,.188,f,a,0,5);_.rotation.y=p}}for(let u of[-.53,.53]){vt(n,.155,1.217,.047,.008,u,.19,.112,c,.002,8),vt(n,.214,.188,.041,.009,u,.194,.752,c,.003,8);for(let d=0;d<5;d++)ht(n,.135,.002,.006,u,.202,.708+d*.022,a)}for(let u of[-1.697,1.697])for(let d of[-.78,.78])Ie(n,[[.046,0],[.077,0],[.074,.008],[.048,.008],[.046,0]],u,.034,d,i,28);vt(n,3.38,.231,.038,.052,0,.054,-.846,r,.006,8);for(let u of[-1.47,-1.04,-.58,.58,1,1.49])Fi(n,u,.09,-.859,2,.108,e,i);vt(n,2.98,.24,.047,.015,-.175,.112,-.862,a,.003,8),vt(n,.459,.266,.043,.081,1.159,.096,-.978,e,.01,9),vt(n,.338,.081,.018,.064,1.159,.103,-1.116,i,.007,9);for(let u=0;u<6;u++){let d=1.019+u*.055;ht(n,.028,.022,.025,d,.118,-1.15,s,.002),En(n,[[d,.097,-1.135],[d,.113,-1.2],[d+.021,.126,-1.283],[d+.048,.143,-1.327]],.01,u===0?De(7093307,.05,.68):a,15,8)}vt(n,.393,.092,.021,.103,1.225,.143,-1.344,e,.006,7),vt(n,.19,.037,.013,.025,1.225,.207,-1.34,a,.003,6);for(let u=0;u<6;u++){let d=1.099+u*.05;ht(n,.033,.041,.004,d,.152,-1.394,a,.001),ht(n,.018,.014,.003,d,.156,-1.397,s,.001)}for(let u of[-1.077,0,1.077]){for(let f of[-.719,.822]){vt(n,.384,.117,.028,.007,u,-.061,f,c,.003,8);for(let p=0;p<6;p++)ht(n,.006,.003,.071,u+(p-2.5)*.045,-.066,f,a)}let d=vt(n,.06,1.141,.025,.007,u+.397,-.06,.092,a,.002,7);d.rotation.y=.026}for(let u of[.997,1.45]){let d=vt(n,.157,.112,.019,.014,u,.088,-1.138,l,.002,6);d.rotation.y=u<1.1?.22:-.22}vt(n,.764,.558,.047,.005,0,.191,.205,a,.002,9),uu(n,.718,.503,0,.197,.203,u=>{u.fillStyle="#d6dfe7",u.font="600 54px Segoe UI",u.fillText("Li-ion",24,64),u.font="27px Segoe UI",u.fillText("RECHARGEABLE BATTERY PACK",24,107,448),u.fillStyle="#a1b5c4",u.fillRect(24,127,458,2),u.font="21px monospace",u.fillText("+ / \u2212   CELL ASSEMBLY",24,165),u.font="41px Segoe UI Symbol",u.fillText("\u267B  \u26A0",24,225);for(let d=0;d<47;d++)u.fillRect(253+d*4,182,d%3?1.4:2.4,36)})}function ky(n,t){let{pcb:e,metal:i,black:s,gold:r,traceInk:o,silk:a}=t,l=new Ve;[[-1.84,-.952],[1.69,-.952],[1.79,-.852],[1.79,.782],[-.371,.782],[-.371,.948],[-.906,.948],[-.906,.85],[-1.003,.85],[-1.003,.948],[-1.242,.948],[-1.242,.782],[-1.84,.782]].forEach(([m,g],y)=>y?l.lineTo(m,-g):l.moveTo(m,-g)),l.closePath();for(let m of[-1.58,1.58])for(let g of[-.7,.7])Oe(l,.043,m,g);Pt(n,l,.06,0,0,0,e,.005,8).rotation.x=-Math.PI/2;let c=Q(2.17,.393,.033);for(let m=0;m<5;m++)Oe(c,.093,-.758+m*.379,0);let h=Pt(n,c,.036,-1.856,.209,0,i,.0045,14);h.rotation.y=-Math.PI/2;let u=Q(.166,2.16,.033);Oe(u,.038,0,.95),Pt(n,u,.036,-1.912,.429,0,i,.004,8).rotation.x=-Math.PI/2;let d=Pt(n,Q(.085,.182,.038),.031,-1.857,.04,1.124,i,.003,9);d.rotation.y=-Math.PI/2;let f=[5011607,9657460,5214573,5331812,10909269].map(m=>De(m,.12,.49));for(let m=0;m<5;m++){let g=-.758+m*.379;vt(n,.239,.246,.041,.166,-1.677,.175,g,s,.009,9);let y=Ie(n,[[.057,-.036],[.077,-.036],[.095,-.012],[.105,.009],[.101,.019],[.066,.019],[.058,.01],[.057,-.036]],-1.892,.209,g,f[m],36);y.rotation.z=Math.PI/2,Wt(n,.057,.008,-1.829,.209,g,s,28).rotation.z=Math.PI/2;for(let b of[-.058,.058])mn(n,[[-1.564,g+b],[-1.32,g+b],[-1.227,g+b*.75]],.035,.01,o),gn(n,-1.228,.035,g+b*.75,.012,i,s)}let p=De(2173751,.21,.46),_=De(12831953,.67,.39);for(let m=0;m<9;m++){let g=.538+m%3*.282,y=-.69+Math.floor(m/3)*.41,b=m%3===0?.104:.074,x=m%3===0?.245:.159;Ie(n,[[0,0],[b*.86,0],[b,.011],[b,x-.021],[b*.93,x-.008],[0,x-.008]],g,.033,y,p,28),Ie(n,[[0,x-.01],[b*.9,x-.01],[b*.87,x+.001],[0,x+.001]],g,.033,y,_,24);for(let S of[0,Math.PI/2]){let E=ht(n,b*1.24,.0013,.009,g,.035+x,y,s);E.rotation.y=S}ht(n,.017,x*.67,b*.34,g+b*.9,.048+x*.43,y,a,.0015)}vt(n,.778,.701,.05,.095,-.391,.091,-.196,s,.009,10);for(let m of[-1,1])for(let g=0;g<15;g++){let y=-.291+g*.0417;ht(n,.018,.013,.113,-.391+y,.043,-.196+m*.378,i,.002),ht(n,.113,.013,.018,-.391+m*.409,.043,-.196+y,i,.002),mn(n,[[-.391+y,-.196+m*.433],[-.391+y*.95,-.196+m*.532],[-.34+y*.95,-.196+m*.58]],.032,.008,o)}for(let m=0;m<20;m++){let g=-1.214+m*.041;if(!(g>-1.02&&g<-.882)){for(let y of[-1,1])vt(n,.028,.117,.004,.003,g,y*.036,.881,r,0,4);mn(n,[[g,.824],[g,.76],[g+.063,.698]],.036,.006,o)}}for(let m=0;m<10;m++){let g=-.747+m*.15;mn(n,[[.171,g],[.322,g],[.38,g+.058],[.493,g+.058]],.036,.008,o),gn(n,.17,.036,g,.012,r,s)}Fi(n,-.327,.056,.319,8,.163,s,i),Fi(n,-1.18,.054,.61,14,.177,s,i);for(let m of[-1.58,1.58])for(let g of[-.7,.7])Ie(n,[[.039,0],[.064,0],[.064,.003],[.039,.003],[.039,0]],m,.034,g,r,20);for(let m=0;m<5;m++){let g=-.758+m*.379;for(let y of[-.065,.065])Ms(n,-1.686,-.033,g+y,.035,i,r),mn(n,[[-1.686,g+y],[-1.46,g+y],[-1.38,g+y*.55],[-1.2,g+y*.55]],-.033,.009,o),Ms(n,-1.2,-.034,g+y*.55,.016,i,r)}for(let m=0;m<9;m++){let g=.538+m%3*.282,y=-.69+Math.floor(m/3)*.41;for(let b of[-.036,.036])Ms(n,g+b,-.033,y,.022,i,r)}for(let m=0;m<3;m++){let g=-.535+m*.303;for(let y=0;y<9;y++){let b=-.806+y*.139;ht(n,.065,.022,.031,b,-.042,g,s,.003);for(let x of[-.034,.034])ht(n,.015,.011,.033,b+x,-.038,g,i,.001);mn(n,[[b+.037,g],[b+.052,g-.041],[b+.052,g-.107]],-.033,.007,o),Ms(n,b+.052,-.034,g-.107,.011,i,r)}}vt(n,.353,.198,.019,.047,1.335,.062,.583,s,.003,6);for(let m=0;m<10;m++)m!==8&&ht(n,.026,.084,.026,1.21+m%5*.061,.12,.544+Math.floor(m/5)*.078,r,.0015);wn(n,"F_AUDIO",.335,.092,1.325,.038,.744,"#24503f"),wn(n,"AUDIO CODEC",.689,.16,-.391,.151,-.196,"#b4c1ce")}function Hy(n,t){let{pcb:e,metal:i,black:s,gold:r,traceInk:o}=t;Cy(n,[[-2,-.535],[2,-.535],[2,.471],[1.93,.471],[1.93,.553],[.392,.553],[.392,.433],[.248,.433],[.248,.553],[-1.93,.553],[-1.93,.471],[-2,.471]],.058,e);for(let a of[-1,1]){for(let l=0;l<8;l++){let c=-1.665+l*.475;if(vt(n,.341,.493,.035,.068,c,a*.063,-.099,s,.004,8),a===1)for(let h=0;h<5;h++){let u=c-.12+h*.059;mn(n,[[u,.169],[u,.229],[u-.016,.258],[u-.016,.349]],.031,.009,o),gn(n,u-.016,.032,.347,.008,r,s)}}for(let l=0;l<71;l++){let c=-1.873+l*.0535;c>.225&&c<.413||vt(n,.036,.148,.006,.003,c,a*.031,.469,r,0,4)}}Fi(n,-1.83,.047,-.438,19,.199,s,i),vt(n,.159,.102,.018,.049,-.02,.055,.284,s,.003,6);for(let a of[-1.58,-.62,.31,1.28]){for(let l=0;l<4;l++)gn(n,a+l*.038,.032,-.368,.01,r,s);wn(n,"DRAM",.211,.078,a-.083,.103,-.08,"#a2b0b5")}wn(n,"DIMM",.312,.105,.059,.034,-.344,"#24503f")}function Vy(n,t){let{pcb:e,metal:i,black:s,gold:r,traceInk:o,silk:a}=t,l=new Ve;l.moveTo(-1.95,-.536),l.lineTo(1.95,-.536),l.lineTo(1.95,.263),l.lineTo(1.723,.263),l.lineTo(1.723,.352),l.lineTo(1.95,.352),l.lineTo(1.95,.536),l.lineTo(-1.95,.536),l.lineTo(-1.95,.123),l.quadraticCurveTo(-1.807,.109,-1.807,0),l.quadraticCurveTo(-1.807,-.109,-1.95,-.123),l.closePath(),Pt(n,l,.066,0,0,0,e,.002,12).rotation.x=Math.PI/2;for(let h=0;h<24;h++){let u=-.496+h*.043;if(!(u>.238&&u<.377)){for(let d of[-1,1])vt(n,.217,.028,.006,.003,1.832,d*.034,u,r,0,4);mn(n,[[1.728,u],[1.654,u],[1.556,u*.93]],.035,.006,o)}}for(let[h,u,d]of[[-1.261,.68,.744],[-.461,.63,.731],[.291,.536,.591],[1.093,.594,.686]]){vt(n,u,d,.05,.081,h,.077,-.024,s,.005,9);for(let f of[-.364,.346])for(let p=0;p<8;p++)gn(n,h-u*.43+p*u*.123,.036,f,.008,i,s)}let c=new Ve;c.moveTo(0,-.16),c.absarc(0,0,.16,-Math.PI/2,Math.PI/2,!1),c.lineTo(0,.121),c.absarc(0,0,.121,Math.PI/2,-Math.PI/2,!0),c.closePath(),Pt(n,c,.002,-1.949,.035,0,r,0,14).rotation.x=-Math.PI/2;for(let h of[-.455,.431])Fi(n,-1.59,.051,h,16,.209,s,i);ht(n,.31,.003,.017,.96,.036,.383,a),wn(n,"NVMe",.57,.158,1.092,.124,-.018,"#a4b6c3");for(let[h,u]of[[-1.261,"NAND"],[-.461,"NAND"],[.291,"CACHE"]])wn(n,u,.346,.09,h,.125,-.021,"#8797a2");for(let h=0;h<7;h++)mn(n,[[.47+h*.055,.385],[.515+h*.052,.41],[.82+h*.049,.41]],.035,.008,o)}function Gy(n,t){let{pcb:e,metal:i,black:s,gold:r,blue:o}=t,a=De(13884388,.44,.46),l=De(10208486,.55,.36);vt(n,3.02,1.52,.069,.061,-.45,.026,0,e,.006,10);let c=Q(3.9,1.51,.092);for(let f=0;f<8;f++)c.holes.push(Q(.035,.399,.016,1.209+f*.079,0,new jt));Pt(n,c,.044,0,-.032,0,a,0,5).rotation.x=-Math.PI/2;for(let f=0;f<47;f++)ht(n,.026,.218,1.392,-1.8+f*.078,.167,0,i);let h=Q(3.872,1.553,.106);for(let f of[-.963,.963])Oe(h,.585,f,0);Pt(n,h,.052,0,.28,0,s,.008,15).rotation.x=-Math.PI/2;for(let f of[-.711,.711])vt(n,3.75,.081,.033,.187,0,.213,f,a,.008,10);let u=Q(1.78,.563,.036);for(let f=0;f<4;f++)u.holes.push(Q(.266,.107,.018,-.52+f*.35,.087,new jt));for(let f=0;f<10;f++)u.holes.push(Q(.055,.101,.024,-.648+f*.141,-.123,new jt));Pt(n,u,.049,-2.008,.178,0,i,.002,7).rotation.y=-Math.PI/2;for(let f=0;f<4;f++)ht(n,.03,.09,.24,-1.967,.265,-.52+f*.35,s,.004),ht(n,.035,.014,.151,-1.991,.258,-.52+f*.35,o,.002);for(let f=0;f<27;f++)vt(n,.053,.154,.006,.004,-1.414+f*.078,.056,.803,r);let d=Vs(.527,.03,9);for(let f of[-.963,.963]){Ie(n,[[.552,0],[.592,0],[.611,.022],[.608,.042],[.556,.043],[.552,0]],f,.313,0,l,56);let p=new he;p.position.set(f,.363,0),p.rotation.x=-Math.PI/2,n.add(p),p.userData.focusSpin=-8,p.add(new Ht(d.clone(),a)),Ie(n,[[0,0],[.125,0],[.143,.015],[.143,.058],[.125,.069],[0,.069]],f,.347,0,s,42),Wt(n,.087,.006,f,.419,0,l,34)}for(let f of[-1.76,1.76])for(let p of[-.64,.64])Py(n,f,.311,p,.035,i,s);for(let f of[-.718,.718])for(let p=0;p<11;p++)ht(n,.015,.032,.005,-1.68+p*.087,.264,f,i);vt(n,.395,.192,.026,.078,1.11,.128,-.773,a,.004,7);for(let f=0;f<4;f++)for(let p=0;p<2;p++)ht(n,.037,.031,.004,.973+f*.087,.108+p*.051,-.873,r);d.dispose()}function Wy(n,t){let{pcb:e,metal:i,black:s,gold:r,blue:o,traceInk:a}=t,l=Q(3.47,3.42,.061);for(let h of[-1.56,1.56])for(let u of[-1.53,1.53])Oe(l,.049,h,u);Pt(n,l,.07,0,0,0,e,.003,9).rotation.x=-Math.PI/2,vt(n,1.001,1.063,.091,.067,-.411,.074,-.601,s,.009,10);let c=Q(.941,.992,.052);c.holes.push(Q(.66,.72,.024,0,0,new jt)),Pt(n,c,.045,-.411,.124,-.601,i,.004,10).rotation.x=-Math.PI/2;for(let h=0;h<14;h++)for(let u=0;u<15;u++)ht(n,.027,.002,.029,-.69+h*.0427,.11,-.89+u*.041,r);for(let h=0;h<4;h++){let u=.43+h*.25;vt(n,.141,1.89,.038,.092,u,.084,-.508,s,.004,7),ht(n,.045,.003,1.6,u,.132,-.508,a);for(let d of[-1.411,.385])vt(n,.132,.11,.02,.06,u,.134,d,h%2?o:i,.004,7)}for(let h=0;h<3;h++){let u=.539+h*.458;vt(n,2.28,.144,.02,.083,-.327,.082,u,s,.004,6),ht(n,2.043,.003,.038,-.359,.125,u,r),ht(n,.088,.028,.133,.837,.119,u,i,.004)}for(let h of[-1.246,-.809,-.366])vt(n,.383,.352,.044,.258,-1.535,.174,h,i,.008,8),ht(n,.013,.12,.228,-1.738,.191,h,s,.002);vt(n,1.403,.304,.042,.133,-.656,.104,-1.368,i,.009,9);for(let h=0;h<25;h++)ht(n,.021,.07,.277,-1.308+h*.054,.186,-1.368,i);vt(n,.621,.601,.066,.133,1.047,.105,.998,o,.009,10);for(let h=0;h<11;h++)ht(n,.022,.056,.541,.791+h*.051,.182,.998,i,.002);Fi(n,-1.34,.057,1.521,15,.178,s,i);for(let h of[-1.56,1.56])for(let u of[-1.53,1.53])Ie(n,[[.043,0],[.069,0],[.069,.004],[.043,.004],[.043,0]],h,.035,u,r,24);for(let h=0;h<15;h++){let u=-.581+h*.047;mn(n,[[.064,u],[.224,u],[.293,u+.059],[.433,u+.059]],.037,.008,a),gn(n,.219,.038,u,.013,r,s)}Wt(n,.166,.042,.673,.059,.344,i,36),Wt(n,.131,.003,.673,.082,.344,s,30),wn(n,"+",.12,.095,.673,.085,.344,"#bec7c9")}function Xy(n,t,e){let i=new he,s={pcb:De(13625050,.18,.62),metal:De(15330801,.66,.34),black:De(12371924,.13,.62),gold:De(15784358,.6,.39),blue:De(10930664,.5,.37),traceInk:De(10929850,.3,.56),silk:De(8359580,.02,.74)};return n==="\u663E\u793A\u5668"||n==="\u7CFB\u7EDF"?Dy(i,e,s):n==="BIOS"?Uy(i,s):n==="NPU"?Ny(i,s):n==="\u5904\u7406\u5668"?Oy(i,t,s):n==="\u5185\u5B58"?Hy(i,s):n==="\u786C\u76D8"?Vy(i,s):n==="\u7535\u6C60"?zy(i,s):n==="\u663E\u5361"?Gy(i,s):n==="\u7F51\u5361"?By(i,s):n==="\u58F0\u5361"?ky(i,s):Wy(i,s),pn(i),i}function qy(n){let t=new dn().setFromObject(n),e=t.getCenter(new D),i=t.getSize(new D);n.position.sub(e);let s=new he;s.add(n),s.scale.setScalar(4.1/Math.max(i.x,i.y,i.z));let r=new he;return r.add(s),r}async function ep(n,t,e){let i=`${n}:${t||""}:${["\u663E\u793A\u5668","\u7CFB\u7EDF"].includes(n)?e?.uuid||"default":""}`;return hu.has(i)||hu.set(i,(async()=>{let s=qy(Xy(n,t,e));return s.userData={source:"procedural",brand:t||"generic"},s})()),(await hu.get(i)).clone(!0)}var np=n=>Math.max(0,Math.min(1,n)),kr=n=>(n=np(n),n*n*n*(10+n*(-15+6*n))),pc=class{constructor(t){Object.assign(this,t),this.current=null,this.pending=null,this.generation=0,this.dragging=null,this.canvas.addEventListener("pointerdown",e=>{if(this.pending&&!this.current){this.post({type:"dismissFocus",requestId:this.requestId});return}let i=this.current;!i||i.closing||(this.dragging={x:e.clientX,y:e.clientY,px:e.clientX,py:e.clientY,moved:!1},i.auto=!1,this.canvas.setPointerCapture(e.pointerId),this.post({type:"focusAutoStopped",requestId:i.requestId}))}),this.canvas.addEventListener("pointermove",e=>{let i=this.dragging;if(!i||!this.current)return;let s=e.clientX-i.px,r=e.clientY-i.py;i.moved||=Math.hypot(e.clientX-i.x,e.clientY-i.y)>4,i.px=e.clientX,i.py=e.clientY,this.drag(s,r)}),this.canvas.addEventListener("pointerup",e=>{let i=this.dragging;this.dragging=null;let s=this.current;if(!(!i||!s||s.closing)&&!i.moved){let r=this.canvas.getBoundingClientRect(),o=new Fs;o.setFromCamera(new at((e.clientX-r.left)/r.width*2-1,1-(e.clientY-r.top)/r.height*2),this.camera),o.intersectObject(s.part,!0).length||this.post({type:"dismissFocus",requestId:s.requestId})}}),this.canvas.addEventListener("pointercancel",()=>this.dragging=null),this.canvas.addEventListener("lostpointercapture",()=>this.dragging=null)}get active(){return!!(this.current||this.pending)}get requestId(){return this.current?.requestId??this.pending?.message.requestId??0}freezeControls(){let t={enabled:this.controls.enabled,damping:this.controls.enableDamping,autoRotate:this.controls.autoRotate},e=this.camera.position.clone(),i=this.camera.quaternion.clone(),s=this.controls.target.clone();return this.controls.enabled=!1,this.controls.autoRotate=!1,this.controls.enableDamping=!1,this.controls.update(),this.camera.position.copy(e),this.camera.quaternion.copy(i),this.controls.target.copy(s),this.camera.updateMatrixWorld(!0),this.controls.enableDamping=t.damping,t}restoreControls(t,e){this.controls.enabled=t.enabled,this.controls.enableDamping=t.damping,this.controls.autoRotate=t.autoRotate,this.restoreAuto(e)}prepare(t,e){if(this.current)return Promise.resolve(null);if(this.pending)return this.pending.promise;let i=this.getModel();if(!i)return Promise.resolve(null);let s={message:t,autoBefore:e,model:i,generation:++this.generation,controls:this.freezeControls()};return this.pending=s,s.promise=(async()=>{let r=await ep(t.label,t.brand,this.getScreenTexture());if(this.pending!==s||s.generation!==this.generation||(await this.prepareObject(r),this.pending!==s||s.generation!==this.generation))return null;let o=new dn().setFromObject(r).getBoundingSphere(new Bn).radius;return{geometry:r,radius:o}})(),s.promise}async start(t,e){if(this.current)return;let i=this.prepare(t,e),s=this.pending,r=await i;if(!r||!s||this.pending!==s||s.generation!==this.generation||this.getModel()!==s.model)return;this.pending=null;let o=s.model,a=t.side==="left"?.75:.25,l=o.position.clone(),c=o.quaternion.clone(),h=o.scale.clone(),u=new he;u.add(r.geometry),u.scale.setScalar(1e-4),this.scene.add(u);let d=[];r.geometry.traverse(_=>{_.userData.focusSpin&&d.push(_)});let f=this.point(.5,.5),p=this.current={label:t.label,requestId:t.requestId??0,model:o,part:u,position:l,rotation:c,scale:h,targetRotation:c.clone().multiply(new Mn().setFromAxisAngle(new D(0,1,0),t.side==="left"?-.3:.3)),horizontal:this.point(a,.5).sub(f),downward:this.point(.5,.78).sub(f),destination:this.point(a,.29),up:new D(0,1,0).applyQuaternion(this.camera.quaternion),origin:new D,controls:s.controls,autoBefore:s.autoBefore,auto:!this.reduced(),fans:d,yaw:["\u663E\u793A\u5668","\u7CFB\u7EDF"].includes(t.label)?-.18:.28,tilt:0,pitch:["\u663E\u793A\u5668","\u7CFB\u7EDF"].includes(t.label)?0:1.02,euler:new ui,orientation:new Mn,progress:0,closing:!1,duration:this.reduced()?0:1040,fit:Math.min(1.4,this.point(.69,.3).distanceTo(this.point(.31,.3))/(2*r.radius),this.point(.5,.08).distanceTo(this.point(.5,.55))/(2*r.radius))};p.start=performance.now(),this.post({type:"focusStarted",requestId:p.requestId}),this.requestFrame()}point(t,e){let i=this.controls.target.clone().project(this.camera);return new D(t*2-1,1-e*2,i.z).unproject(this.camera)}markerPosition(t){let e=this.getMarker(t.label);return e?e.getWorldPosition(t.origin):t.origin.copy(t.model.position)}update(t,e){let i=this.current;if(!i)return!1;let s=i.duration?np((t-i.start)/i.duration):1,r=kr(s);if(i.closing)return i.progress=i.closeProgress*(1-r),i.model.position.lerpVectors(i.closePosition,i.position,r),i.model.quaternion.slerpQuaternions(i.closeRotation,i.rotation,r),i.model.scale.lerpVectors(i.closeScale,i.scale,r),i.part.position.lerpVectors(i.closePartPosition,this.markerPosition(i),r),i.part.scale.setScalar(Math.max(1e-4,i.closePartScale*(1-r))),s===1?(this.finish(i),!1):!0;i.progress=r,i.model.position.copy(i.position).addScaledVector(i.horizontal,kr(s/.68)).addScaledVector(i.downward,kr((s-.2)/.8)),i.model.quaternion.copy(i.rotation).slerp(i.targetRotation,kr(s/.9)),i.model.scale.copy(i.scale).multiplyScalar(1-.22*r);let o=kr((s-.42)/.58);i.part.position.copy(this.markerPosition(i)).lerp(i.destination,o),i.part.position.addScaledVector(i.up,Math.sin(o*Math.PI)*.22),i.part.scale.setScalar(Math.max(1e-4,o*i.fit)),i.auto&&(i.yaw+=e*.22*kr((o-.35)/.65)),i.part.quaternion.copy(this.camera.quaternion).multiply(i.orientation.setFromEuler(i.euler.set(i.pitch+i.tilt,i.yaw,0)));let a=i.fans.length>0&&!this.reduced();if(a)for(let l of i.fans)l.rotateZ(l.userData.focusSpin*e);return s<1||i.auto||a}drag(t,e){let i=this.current;!i||i.closing||(i.auto&&this.post({type:"focusAutoStopped",requestId:i.requestId}),i.auto=!1,i.yaw+=t*.009,i.tilt=ke.clamp(i.tilt+e*.008,-1.2,1.2),this.requestFrame())}close(t=!1,e){if(e!==void 0&&e!==this.requestId)return;if(this.dragging=null,this.pending){let s=this.pending;this.pending=null,this.generation++,this.restoreControls(s.controls,s.autoBefore),this.post({type:"focusClosed",requestId:s.message.requestId??0}),this.requestFrame();return}let i=this.current;if(i){if(t){this.finish(i),this.requestFrame();return}i.closing||(this.generation++,i.closePosition=i.model.position.clone(),i.closeRotation=i.model.quaternion.clone(),i.closeScale=i.model.scale.clone(),i.closePartPosition=i.part.position.clone(),i.closePartScale=i.part.scale.x,i.closeProgress=i.progress,i.closing=!0,i.auto=!1,i.duration=this.reduced()?0:680,i.start=performance.now(),this.requestFrame())}}finish(t){this.scene.remove(t.part),t.model.position.copy(t.position),t.model.quaternion.copy(t.rotation),t.model.scale.copy(t.scale),this.current=null,this.restoreControls(t.controls,t.autoBefore),this.post({type:"focusClosed",requestId:t.requestId})}state(){if(!this.current)return this.pending?{label:this.pending.message.label,preparing:!0}:null;let t=this.current,e=[];return t.part.traverse(i=>{if(i.isMesh)for(let s of Array.isArray(i.material)?i.material:[i.material])e.some(r=>r.name===s.name)||e.push({name:s.name,type:s.type,color:s.color?.getHexString(),metalness:s.metalness,roughness:s.roughness,map:s.map?.image?{width:s.map.image.width,height:s.map.image.height}:null})}),{label:t.label,requestId:t.requestId,progress:t.progress,autoRotate:t.auto,closing:t.closing,partVisible:!0,asset:t.part.children[0]?.userData,rotation:t.part.rotation.toArray(),modelPosition:t.model.position.toArray(),fanPose:t.fans.map(i=>i.quaternion.toArray()),materials:e}}};var mc=class{constructor(t,e,i){this.getScreen=t,this.studio=e,this.fill=i,this.active=!1,this.overlay=document.createElement("canvas"),this.overlay.setAttribute("aria-hidden","true"),this.overlay.style.cssText="position:absolute;inset:0;width:100%;height:100%;pointer-events:none;display:none",document.body.append(this.overlay)}setActive(t){if(this.active!==t)if(this.active=t,t){this.started=performance.now(),this.lastScreen=0,this.screenFrames=0,this.samples=[],this.sample={cpuTemp:-1,gpuTemp:-1,cpuLoad:-1,gpuLoad:-1},this.canvas=document.createElement("canvas"),this.canvas.width=1024,this.canvas.height=640,this.texture=new cn(this.canvas),this.texture.colorSpace=Te;let e=this.getScreen();this.original=e.map,e.map=this.texture,e.needsUpdate=!0,this.studioColor=this.studio.color.clone(),this.fillColor=this.fill.color.clone(),this.studio.color.set(16766368),this.fill.color.set(16754272),this.overlay.style.display="block"}else{let e=this.getScreen();e?.map===this.texture&&(e.map=this.original,e.needsUpdate=!0),this.texture?.dispose(),this.texture=null,this.original=null,this.canvas=null,this.studio.color.copy(this.studioColor),this.fill.color.copy(this.fillColor),this.overlay.style.display="none"}}setSample(t){this.active&&(this.sample=t,this.samples.push({cpu:t.cpuLoad,gpu:t.gpuLoad}),this.samples.length>60&&this.samples.shift(),this.lastScreen=0)}update(t,e,i){if(!this.active)return;let s=(t-this.started)/1e3;t-this.lastScreen>250&&(this.paintScreen(s,i),this.lastScreen=t);let r=Math.max(1,Math.round(innerWidth)),o=Math.max(1,Math.round(innerHeight));(this.overlay.width!==r||this.overlay.height!==o)&&(this.overlay.width=r,this.overlay.height=o);let a=this.overlay.getContext("2d");a.clearRect(0,0,r,o);let l=e.\u6563\u70ED||[.5,.7],c=Math.max(.15,Math.min(.85,l[0]))*r,h=Math.max(.35,Math.min(.92,l[1]))*o,u=.45+.25*Math.min(1,s/15),d=a.createRadialGradient(c,h,0,c,h,r*.8);if(d.addColorStop(0,`rgba(255,139,42,${u*.16})`),d.addColorStop(1,"rgba(255,190,80,0)"),a.fillStyle=d,a.fillRect(0,0,r,o),!i)for(let f=0;f<8;f++){let p=(s*.26+f*.137)%1,_=(f-3.5)*r*.047,m=p*o*.42,g=c+_+Math.sin(s*1.4+f)*8;a.beginPath(),a.moveTo(g,h-m),a.bezierCurveTo(g-14,h-m-20,g+16,h-m-48,g+Math.sin(s+f)*10,h-m-76),a.strokeStyle=`rgba(255,205,131,${Math.sin(p*Math.PI)*u*.3})`,a.lineWidth=1.3+f%3*.5,a.stroke()}}paintScreen(t,e){let i=this.canvas.getContext("2d"),s=1024,r=640,o=i.createLinearGradient(0,0,s,r);o.addColorStop(0,"#341c20"),o.addColorStop(.5,"#7f321e"),o.addColorStop(1,"#d77832"),i.fillStyle=o,i.fillRect(0,0,s,r);let a=800+(e?0:Math.sin(t*.2)*24),l=i.createRadialGradient(a,160,8,a,160,300);l.addColorStop(0,"#ffdc80"),l.addColorStop(.22,"#ffc16c88"),l.addColorStop(1,"#ffaf4300"),i.fillStyle=l,i.fillRect(0,0,s,r),i.fillStyle="#ffe9c8",i.font="500 24px Segoe UI",i.fillText("TUBA / STABILITY CHECK",56,62),i.font="600 56px Segoe UI",i.fillText("\u70E4\u673A\u8FDB\u884C\u4E2D",56,140),i.font="24px Consolas",i.fillText(`${Math.floor(t/60).toString().padStart(2,"0")}:${Math.floor(t%60).toString().padStart(2,"0")}`,56,188);let c=(u,d)=>Number.isFinite(u)&&u>=0?`${Math.round(u)}${d}`:"--",h=[["CPU \u6E29\u5EA6",c(this.sample.cpuTemp,"\xB0C")],["GPU \u6E29\u5EA6",c(this.sample.gpuTemp,"\xB0C")],["CPU \u8D1F\u8F7D",c(this.sample.cpuLoad,"%")],["GPU \u8D1F\u8F7D",c(this.sample.gpuLoad,"%")]];for(let u=0;u<h.length;u++){let d=56+u%2*440,f=260+Math.floor(u/2)*110;i.fillStyle="#f9cda9",i.font="22px Segoe UI",i.fillText(h[u][0],d,f),i.fillStyle="#fff0d6",i.font="600 44px Segoe UI",i.fillText(h[u][1],d,f+48)}i.strokeStyle="#ffd69666",i.lineWidth=1,i.beginPath(),i.moveTo(56,580),i.lineTo(960,580),i.stroke();for(let[u,d]of[["cpu","#ffdc91"],["gpu","#ffa17c"]]){i.strokeStyle=d,i.lineWidth=3,i.beginPath();let f=!1;for(let p=0;p<this.samples.length;p++){let _=this.samples[p][u];if(!(_>=0)){f=!1;continue}let m=56+p*904/59,g=574-Math.min(100,_)*.7;f?i.lineTo(m,g):i.moveTo(m,g),f=!0}i.stroke()}i.fillStyle="#ffe1a0",i.fillRect(56+(e?0:t*.12%1)*824,606,80,3),this.texture.needsUpdate=!0,this.screenFrames++}state(){return{active:this.active,screenFrames:this.screenFrames??0,sample:this.sample??null}}};function ip(n=!1){let t=[],e=(s,r,o,a,l=1,c=1)=>t.push({id:s,label:r,x:o,z:a,w:l,h:c}),i=(s,r)=>{let o=0;for(let[a,l,c=1]of s)e(a,l,o,r,c),o+=c};e(27,"Esc",0,0);for(let s=0;s<12;s++)e(112+s,`F${s+1}`,2+s+Math.floor(s/4)*.5,0);if(i([[192,"~  `"],..."1234567890".split("").map(s=>[s.charCodeAt(0),s]),[189,"\u2212  _"],[187,"+  ="],[8,"Backspace",2]],1.4),i([[9,"Tab",1.5],..."QWERTYUIOP".split("").map(s=>[s.charCodeAt(0),s]),[219,"{  ["],[221,"}  ]"],[220,"|  \\",1.5]],2.4),i([[20,"Caps Lock",1.75],..."ASDFGHJKL".split("").map(s=>[s.charCodeAt(0),s]),[186,":  ;"],[222,`"  '`],[13,"Enter",2.25]],3.4),i([[160,"Shift",2.25],..."ZXCVBNM".split("").map(s=>[s.charCodeAt(0),s]),[188,"<  ,"],[190,">  ."],[191,"?  /"],[161,"Shift",2.75]],4.4),i([[162,"Ctrl",1.25],[91,"Win",1.25],[164,"Alt",1.25],[32,"Space",5],[165,"Alt",1.25],[92,"Win",1.25],[57470,"Copilot",1.25],[93,"Menu",1.25],[163,"Ctrl",1.25]],5.4),[[44,"PrtSc"],[145,"ScrLk"],[19,"Pause"]].forEach(([s,r],o)=>e(s,r,15.5+o,0)),[[45,"Insert"],[36,"Home"],[33,"PgUp"],[46,"Delete"],[35,"End"],[34,"PgDn"]].forEach(([s,r],o)=>e(s,r,15.5+o%3,1.4+Math.floor(o/3))),e(38,"\u2191",16.5,4.4),[[37,"\u2190"],[40,"\u2193"],[39,"\u2192"]].forEach(([s,r],o)=>e(s,r,15.5+o,5.4)),!n){[[144,"Num"],[111,"/"],[106,"\xD7"],[109,"\u2212"]].forEach(([s,r],o)=>e(s,r,19+o,1.4));for(let s=0;s<3;s++)for(let r=0;r<3;r++){let o=7-s*3+r;e(96+o,`${o}`,19+r,2.4+s)}e(107,"+",22,2.4,1,2),e(57372,"Enter",22,4.4,1,2),e(96,"0",19,5.4,2),e(110,".",21,5.4)}return t}function du(n,t,e,i,s){let r=n-e,o=Math.exp(-s*i),a=t+s*r;return[e+(r+a*i)*o,(t-s*a*i)*o]}var sp=1e3;function rp({renderer:n,invalidate:t,post:e=()=>{},offset:i=0,scale:s=1,floor:r=!0,lighting:o=!0}){let a=new he;a.position.z=i,a.scale.setScalar(s);let l=new an(34,1,.1,200);o&&a.add(new Ns(16777215,13950441,1));let c=new qi(16777215,2.25);c.position.set(-9,15,9),c.castShadow=!0,c.shadow.mapSize.set(1024,1024),c.shadow.camera.left=-18,c.shadow.camera.right=18,c.shadow.camera.top=18,c.shadow.camera.bottom=-18,c.shadow.camera.near=4,c.shadow.camera.far=48,c.shadow.camera.updateProjectionMatrix(),c.shadow.normalBias=.035,c.shadow.bias=-15e-5,c.shadow.radius=2,o&&a.add(c);let h=new qi(16777215,.35);h.position.set(10,7,-7),o&&a.add(h);let u=q=>Ye(q),d=u(14673378,{rough:.95,bump:.02,freq:.22}),f=new Ht(new hn(200,200),d);f.rotation.x=-Math.PI/2,f.position.y=-5.2,f.receiveShadow=!0,r&&a.add(f);let p=u(13350294),_=u(11112302),m=u(7309212,{bump:.01}),g=new he;a.add(g);function y(q,ot,ut,Nt,F){let lt=new Ht(q,ot);return lt.position.set(ut,Nt,F),lt.castShadow=!0,lt.receiveShadow=!0,g.add(lt),lt}y(new Zn(34,.7,15,4,.32),p,0,-.6,0),y(new Zn(26.5,.16,9.6,4,.07),m,0,-.18,.1);{let q=[];for(let ut of[-14.5,14.5])for(let Nt of[-5.6,5.6])q.push(new Ei(.55,.42,4.3,20).translate(ut,-3.1,Nt));let ot=Di(q);q.forEach(ut=>ut.dispose()),y(ot,_,0,0,0)}{let q=[[0,0],[1.05,0],[1.18,.12],[1.2,1.5],[1.12,1.62],[1.02,1.6],[1,.22],[0,.2]].map(([lt,O])=>new at(lt,O)),ot=new as(q,32),ut=new Ai(.5,.13,12,24,Math.PI).rotateZ(-Math.PI/2).translate(1.22,.82,0);y(Di([ot,ut]),u(15234650),9.2,-.17,-5.3),y(new Ei(1.5,1.5,.12,32),u(4015444),9.2,-.19,-5.3),y(new Zn(2.6,.28,3.4,3,.1),u(14918972),-12.4,-.1,.4).rotation.y=.18,y(new Zn(2.6,.05,3.4,3,.02),u(15985362),-12.4,.07,.4).rotation.y=.18;let Nt=Di([new Ei(.16,.16,3.4,14).rotateZ(Math.PI/2),new mo(.16,.5,14).rotateZ(-Math.PI/2).translate(1.95,0,0)]);y(Nt,u(6004712),3.4,.02,5.4).rotation.y=-.5,y(new as([[0,0],[.7,0],[.82,.1],[.95,1],[.88,1.08],[0,1]].map(([lt,O])=>new at(lt,O)),28),u(15130836),-9.2,-.17,-5.4);let F=[];for(let lt=0;lt<7;lt++){let O=lt*Math.PI*2/7,_t=.35+lt%3*.16;F.push(new wi(.42,14,10).scale(1,2.1,.5).rotateZ(_t).rotateY(O).translate(Math.cos(O)*.3,1.5+lt%2*.28,Math.sin(O)*.3))}y(Di(F),u(5224591,{bump:.02}),-9.2,-.17,-5.4)}let b=Zo(30,13,2366484,.34,[[0,.92],[.5,.56],[.82,.14],[1,0]]);b.position.set(0,-.09,.2),a.add(b);let x=new Ht(new hn(33.6,14.6),new Us({opacity:.2,color:2760728,depthWrite:!1}));x.rotation.x=-Math.PI/2,x.position.y=-.246,x.receiveShadow=!0,a.add(x);let S,E=[],C,v=!1,w=!1,A=new Gt("#1677b9"),L=new Map,U=new Set,P=new Set,I=new Gt,z=new Gt,H=new Gt("#7fd8b4"),X=new Gt("#123d63"),rt=new Gt("#2b3338"),J=new Gt("#f7fbff"),tt=!0,et=0,Lt=0,Ct=null,se=!1,ee=!0,re="\u7B49\u5F85\u6309\u952E",K="\u534A\u4FEF\u89C6 \xB7 \u5168\u666F",nt=matchMedia("(prefers-reduced-motion: reduce)").matches,bt=matchMedia("(prefers-reduced-motion: reduce)"),Xt=q=>{nt=q.matches,gt()};bt.addEventListener("change",Xt);let St=[0,17,19,0,0,0],qt=[0,0,0,0,0,0],le=[...St],it=document.createElement("canvas");it.width=2048,it.height=1024;let ct=new cn(it);ct.colorSpace=Te,ct.magFilter=tn,ct.minFilter=Pi,ct.anisotropy=Math.min(16,n.capabilities.getMaxAnisotropy());let dt=new en({map:ct,vertexColors:!0,transparent:!0,toneMapped:!1,depthWrite:!1,polygonOffset:!0,polygonOffsetFactor:-1}),ft=new Fs,yt=new at,Bt=new qe;function Vt(q,ot,ut,Nt,F,lt){let O=new Ht(q,ot);return O.position.set(Nt,F,lt),O.castShadow=!0,O.receiveShadow=!0,ut.add(O),O}function Zt(q,ot){let ut=q-.12,Nt=ot-.12,F=new Zn(ut,.3,Nt,3,Math.min(.11,Math.min(ut,Nt)*.3)),lt=F.attributes.position;for(let O=0;O<lt.count;O++){let _t=ke.clamp(lt.getY(O)/.3+.5,0,1),xt=1-.075*_t,Y=(Math.abs(lt.getX(O))/(ut/2))**2+(Math.abs(lt.getZ(O))/(Nt/2))**2,pt=_t>.98?.018*(1-Math.min(1,Y)):0;lt.setXYZ(O,lt.getX(O)*xt,lt.getY(O)-pt,lt.getZ(O)*xt)}return F.computeVertexNormals(),F}function $t(){if(S){a.remove(S);let Y=new Set;S.traverse(pt=>{pt.isInstancedMesh&&pt.dispose(),pt.isMesh&&(pt.geometry.dispose(),pt.material!==dt&&Y.add(pt.material))}),Y.forEach(pt=>pt.dispose())}S=new he,a.add(S),L.clear();let q=ip(v),ot=v?18.5:23;S.position.set(-ot/2,0,-3.2);let ut=u(4146772),Nt=u(2765115),F=u(2370099);Vt(new Zn(ot+.5,.35,6.9,4,.14),ut,S,ot/2,-.045,3.2),Vt(new Zn(ot+.3,.14,6.7,3,.05),Nt,S,ot/2,.18,3.2),Vt(new Zn(.11,.11,3.4,2,.04),F,S,ot*.7,-.15,-1.85);let lt=u(16777215,{rough:.86,bump:.03,freq:.5}),O=new Map;q.forEach(Y=>{let pt=`${Y.w}x${Y.h}`;O.has(pt)||O.set(pt,[]),O.get(pt).push(Y)}),E=[];for(let Y of O.values()){let pt=new rs(Zt(Y[0].w,Y[0].h),lt,Y.length);pt.castShadow=!0,pt.receiveShadow=!0,pt.instanceMatrix.setUsage(ko),pt.userData.ids=Y.map(At=>At.id),S.add(pt),E.push(pt)}let _t=[];q.forEach((Y,pt)=>{let At=new he;At.position.set(Y.x+Y.w/2,.33,Y.z+Y.h/2);let be=E.find(zi=>zi.userData.ids.includes(Y.id)),ge=be.userData.ids.indexOf(Y.id);Bt.position.set(At.position.x,.48,At.position.z),Bt.scale.set(1,1,1),Bt.updateMatrix(),be.setMatrixAt(ge,Bt.matrix),be.setColorAt(ge,new Gt("#f2efe8"));let _n=new hn(Math.min(Y.w-.24,1.9),Math.min(Y.h-.2,.84)),Pn=_n.attributes.uv;for(let zi=0;zi<Pn.count;zi++)Pn.setXY(zi,(pt%16+Pn.getX(zi))/16,1-(Math.floor(pt/16)+1-Pn.getY(zi))/8);_n.rotateX(-Math.PI/2),_n.translate(At.position.x,.632,At.position.z),_t.push(_n),L.set(Y.id,{...Y,group:At,depth:0,speed:0,color:new Gt("#f2efe8"),labelIndex:pt,cap:be,capIndex:ge})}),C=Di(_t),_t.forEach(Y=>Y.dispose()),C.attributes.position.setUsage(ko);let xt=new Kt(new Float32Array(C.attributes.position.count*3),3);for(let Y=0;Y<xt.count;Y++)xt.setXYZ(Y,rt.r,rt.g,rt.b);xt.setUsage(ko),C.setAttribute("color",xt),S.add(new Ht(C,dt));for(let Y of E)Y.computeBoundingSphere(),Y.instanceMatrix.needsUpdate=!0,Y.instanceColor&&(Y.instanceColor.needsUpdate=!0);tt=!0,_e(),$(),R()}function N(){let q=it.getContext("2d");q.clearRect(0,0,2048,1024),q.textAlign="center",q.textBaseline="middle",q.fillStyle="#ffffff";for(let ot of L.values()){let ut=ot.label.length>5?26:ot.label.length>2?36:ot.label.length>1?48:70;q.font=`bold ${ut}px Consolas,monospace`,q.fillText(ot.label,ot.labelIndex%16*128+64,Math.floor(ot.labelIndex/16)*128+64,117),(ot.id===70||ot.id===74)&&(q.globalAlpha=.5,q.fillRect(ot.labelIndex%16*128+51,Math.floor(ot.labelIndex/16)*128+106,26,3),q.globalAlpha=1)}ct.needsUpdate=!0}function _e(){d.color.set(w?"#262e32":"#dfe5e2"),m.color.set(w?"#3b4a58":"#6f879c"),p.color.set(w?"#4a433c":"#cbb596"),_.color.set(w?"#3a342e":"#a98f6e"),b.material.opacity=w?.5:.34,N(),gt()}function ie(){let q=Math.max(22,(v?20:24.6)/(2*Math.tan(ke.degToRad(l.fov/2))*l.aspect)*1.1);return[q*.24*s,q*.81*s,q*.76*s+i,0,-.6*s,i]}function R(){clearTimeout(Lt),Lt=0,Ct=null,le=ie(),K="\u534A\u4FEF\u89C6 \xB7 \u5168\u666F",$(),gt()}function M(q,ot=!1){let ut=L.get(q);if(!ut)return;Ct=q;let Nt=(ut.group.position.x+S.position.x)*s,F=(ut.group.position.z+S.position.z)*s+i,lt=Math.max(8.5,6.8/Math.max(.5,l.aspect))*s;le=[Nt+1.2*s,lt*.85,F+lt*.87,Nt,.25*s,F],K=ot?`${ut.label} \xB7 \u89C6\u89D2\u9884\u89C8`:`${W(ut)} \xB7 \u6309\u952E\u7279\u5199`,$(),gt()}function k(){clearTimeout(Lt),Lt=0,P.size||(Lt=setTimeout(R,sp))}function W(q){return[160,162,164,91].includes(q.id)?`\u5DE6 ${q.label}`:[161,163,165,92].includes(q.id)?`\u53F3 ${q.label}`:q.id===57372?"\u6570\u5B57\u533A Enter":q.id>=96&&q.id<=111?`\u6570\u5B57\u533A ${q.label}`:q.label}function $(){let q=[...U].filter(ut=>L.has(ut)).length,ot=[...P].map(ut=>L.get(ut)).filter(Boolean);e({type:"stats",count:q,total:L.size,last:re,held:ot.length,view:K})}function mt(q){if(!se)switch(q.type){case"key":{let ot=Number(q.key),ut=L.get(ot);q.down?(clearTimeout(Lt),P.add(ot),ut?(U.add(ot),re=W(ut),M(ot)):re=`\u6269\u5C55\u952E 0x${ot.toString(16).toUpperCase()}`):(P.delete(ot),k()),$(),gt();break}case"layout":v!==!!q.compact&&(v=!!q.compact,$t());break;case"theme":{w=!!q.dark,/^#[\da-f]{6}$/i.test(q.accent||"")&&A.set(q.accent),_e();break}case"reset":U.clear(),re="\u7B49\u5F85\u6309\u952E",$(),R();break;case"panorama":R();break}}function gt(){se||t()}function j(q){if(se)return!1;let ot=Math.min(.05,Math.max(0,et?(q-et)/1e3:1/60));et=q;let ut=!1;for(let O=0;O<St.length;O++)[St[O],qt[O]]=nt?[le[O],0]:du(St[O],qt[O],le[O],ot,9),(Math.abs(St[O]-le[O])>1e-4||Math.abs(qt[O])>1e-4)&&(ut=!0);l.position.set(...St.slice(0,3)),l.lookAt(...St.slice(3));let Nt=!1,F=new Set,lt=new Set;for(let O of L.values()){let _t=O.depth,xt=P.has(O.id),Y=xt?-.17:0;if(O.wasDown!==xt){O.wasDown=xt;let pt=xt?J:rt;for(let At=0;At<4;At++)C.attributes.color.setXYZ(O.labelIndex*4+At,pt.r,pt.g,pt.b);Nt=!0}if([O.depth,O.speed]=nt?[Y,0]:du(O.depth,O.speed,Y,ot,xt?32:23),O.group.position.y=.33+O.depth,O.depth!==_t){Bt.position.set(O.group.position.x,.48+O.depth,O.group.position.z),Bt.scale.set(1,1,1),Bt.updateMatrix(),O.cap.setMatrixAt(O.capIndex,Bt.matrix),F.add(O.cap);for(let pt=0;pt<4;pt++)C.attributes.position.setY(O.labelIndex*4+pt,.632+O.depth)}(Math.abs(O.depth-Y)>1e-4||Math.abs(O.speed)>1e-4)&&(ut=!0,tt=!0),I.set(O.id===27?"#f0896b":O.label.length>1?"#c9d0d6":"#f2efe8"),U.has(O.id)&&I.lerp(H,.68),z.copy(A).lerp(X,.12),xt&&I.copy(z),Math.abs(O.color.r-I.r)+Math.abs(O.color.g-I.g)+Math.abs(O.color.b-I.b)>.001&&(O.color.lerp(I,nt?1:1-Math.exp(-ot*18)),O.cap.setColorAt(O.capIndex,O.color),lt.add(O.cap),ut=!0)}for(let O of F)O.instanceMatrix.needsUpdate=!0;for(let O of lt)O.instanceColor.needsUpdate=!0;return Nt&&(C.attributes.color.needsUpdate=!0),tt&&(n.shadowMap.needsUpdate=!0,tt=!1),ut}function st(q,ot){l.aspect=q/Math.max(ot,1),l.updateProjectionMatrix(),Ct===null?le=ie():M(Ct),gt()}function Mt(q){if(!ee||se)return;yt.set(q.clientX/innerWidth*2-1,-q.clientY/innerHeight*2+1),ft.setFromCamera(yt,l),a.updateMatrixWorld(!0);let ot=ft.intersectObjects(E,!1)[0];ot&&(M(ot.object.userData.ids[ot.instanceId],!0),k())}n.domElement.addEventListener("pointerdown",Mt);function zt(q){ee=q,P.clear(),clearTimeout(Lt),Lt=0,et=0,q&&R()}function Et(){if(se)return;se=!0,clearTimeout(Lt),n.domElement.removeEventListener("pointerdown",Mt),bt.removeEventListener("change",Xt);let q=new Set,ot=new Set;a.traverse(ut=>{ut.isInstancedMesh&&ut.dispose(),ut.isMesh&&(q.add(ut.geometry),ot.add(ut.material))}),q.forEach(ut=>ut.dispose()),ot.forEach(ut=>ut.dispose()),r||(f.geometry.dispose(),d.dispose()),ct.dispose(),c.shadow.dispose()}return $t(),st(innerWidth,innerHeight),le=ie(),St.splice(0,6,...le),j(performance.now()),et=0,{scene:a,camera:l,update:j,resize:st,receive:mt,setActive:zt,dispose:Et,get targetPoint(){return new D(...St.slice(3))},setLightWeight(q){a.traverse(ot=>{ot.isLight&&(ot.userData.baseIntensity??=ot.intensity,ot.intensity=ot.userData.baseIntensity*q)})},getState:()=>({floor:r,lighting:o,compact:v,held:[...P],visited:[...U],focused:Ct,pose:[...St],target:[...le],keyCount:L.size,capDraws:E.length})}}var Ss=["#58c9a4","#f5b83d","#f0705f","#9d8be0","#5aa9f5","#f7d774","#f08fbe"];var op=(n,t,e)=>{let i=parseInt(n.slice(1),16),s=r=>Math.round(r+(e-r)*t);return`rgb(${s(i>>16)},${s(i>>8&255)},${s(i&255)})`},Yy=(n,t)=>op(n,t,24),Zy=(n,t)=>op(n,t,255),gc=class{constructor(){this.canvas=document.createElement("canvas"),this.canvas.setAttribute("aria-hidden","true"),this.canvas.style.cssText="position:absolute;inset:0;width:100%;height:100%;pointer-events:none;display:none",document.body.append(this.canvas),this.active=!1,this.running=!1,this.reduced=!1,this.dark=!1,this.particles=[],this.started=0,this.last=0}start({reduced:t=!1,dark:e=!1}={}){if(this.active=!0,this.reduced=t,this.dark=e,this.started=performance.now(),this.last=this.started,this.running=!t,this.canvas.style.display="block",this.particles=[],t)return;let i=731,s=()=>(i=Math.imul(i,1664525)+1013904223>>>0,i/4294967296);for(let r=0;r<96;r++){let o=r%2?1:-1;this.particles.push({kind:"ribbon",delay:s()*.5,ox:o>0?.9:.1,oy:.96,vx:-o*(150+s()*430),vy:-(520+s()*620),w:13+s()*15,h:6+s()*5,spin:(s()-.5)*9,angle:s()*Math.PI,flip:s()*6.28,flipSpeed:5+s()*7,sway:s()*6.28,swaySpeed:2+s()*3,swayAmp:16+s()*34,color:Ss[r%Ss.length],depth:.55+s()*.45})}for(let r=0;r<22;r++){let o=r%2?1:-1;this.particles.push({kind:"streamer",delay:.05+s()*.45,ox:o>0?.92:.08,oy:.94,vx:-o*(120+s()*320),vy:-(640+s()*520),length:80+s()*100,width:4+s()*3,sway:s()*6.28,swaySpeed:3+s()*3,color:Ss[(r+2)%Ss.length],depth:.6+s()*.4})}for(let r=0;r<44;r++)this.particles.push({kind:"glitter",delay:.15+s()*1.1,ox:.08+s()*.84,oy:-.04,vx:(s()-.5)*60,vy:110+s()*150,size:2.6+s()*3,twinkle:s()*6.28,twinkleSpeed:7+s()*9,color:r%4?Ss[r%Ss.length]:"#ffcf5a",depth:.5+s()*.5});for(let r=0;r<40;r++)this.particles.push({kind:"ribbon",delay:.25+s()*1.5,ox:.06+s()*.88,oy:-.06,vx:(s()-.5)*90,vy:120+s()*190,w:11+s()*13,h:5+s()*5,spin:(s()-.5)*7,angle:s()*Math.PI,flip:s()*6.28,flipSpeed:4+s()*6,sway:s()*6.28,swaySpeed:2+s()*3,swayAmp:22+s()*40,color:Ss[(r+3)%Ss.length],depth:.5+s()*.5})}stop(){this.active=this.running=!1,this.particles=[],this.canvas.style.display="none"}update(t){if(!this.active)return!1;let e=Math.max(1,innerWidth),i=Math.max(1,innerHeight),s=Math.min(2,devicePixelRatio||1);(this.canvas.width!==Math.round(e*s)||this.canvas.height!==Math.round(i*s))&&(this.canvas.width=Math.round(e*s),this.canvas.height=Math.round(i*s));let r=this.canvas.getContext("2d");r.setTransform(s,0,0,s,0,0),r.clearRect(0,0,e,i);let o=Math.max(0,(t-this.started)/1e3),a=Math.min(.1,Math.max(0,(t-(this.last||t))/1e3));this.last=t;let l=this.reduced?1:Math.min(1,o/.9),c=Math.max(.6,Math.min(e,i)/640);r.save(),r.translate(e*.5,i*.89),r.scale(1,.16);let h=Math.min(e*.3,i*.8),u=r.createRadialGradient(0,0,h*.22,0,0,h);if(u.addColorStop(0,"rgba(115,199,165,0)"),u.addColorStop(.62,`rgba(115,199,165,${l*(this.dark?.15:.1)})`),u.addColorStop(1,"rgba(115,199,165,0)"),r.fillStyle=u,r.beginPath(),r.arc(0,0,h,0,Math.PI*2),r.fill(),!this.reduced)for(let[p,_]of[[0,.26],[.28,.16]]){let m=(o-p)/1.7;m<0||m>1||(r.strokeStyle=`rgba(151,211,184,${(1-m)*_})`,r.lineWidth=1.2+(1-m)*1.6,r.beginPath(),r.arc(0,0,h*(.55+.5*m),0,Math.PI*2),r.stroke())}if(r.restore(),this.reduced||o>=3.5)return this.running=!1,this.particles=[],!1;let d=Math.min(1,(3.5-o)/.8),f=980*c;for(let p of this.particles){let _=o-p.delay;if(_<0||(p.x===void 0&&(p.x=e*p.ox,p.y=i*p.oy),p.vx*=Math.exp(-1.7*a),p.vy=p.vy*Math.exp(-.9*a)+f*a*(p.kind==="glitter"?.25:.72),p.x+=(p.vx+Math.sin(_*p.swaySpeed+p.sway)*(p.swayAmp||0))*a,p.y+=p.vy*a,p.y>i+60||p.x<-80||p.x>e+80))continue;let m=d*(p.kind==="glitter"?.5+.5*Math.sin(_*p.twinkleSpeed+p.twinkle):1);r.save(),r.globalAlpha=Math.max(0,Math.min(1,m))*(.72+.28*p.depth),p.kind==="ribbon"?this.ribbon(r,p,_,c):p.kind==="streamer"?this.streamer(r,p,_,c):this.glitter(r,p,_,c),r.restore()}return this.running=!0,!0}ribbon(t,e,i,s){let r=e.w*s*(.62+.38*e.depth),o=e.h*s,a=Math.cos(e.flip+i*e.flipSpeed),l=t.globalAlpha;t.translate(e.x,e.y),t.rotate(e.angle+e.spin*i*.35),t.globalAlpha=l*.18,t.fillStyle="#1b1712",t.fillRect(-r/2+2*s,-o/2+3*s,r,o),t.globalAlpha=l,t.scale(1,Math.max(.2,Math.abs(a)));let c=a>0,h=c?e.color:Yy(e.color,.4),u=t.createLinearGradient(-r/2,0,r/2,0);u.addColorStop(0,h),u.addColorStop(.5,c?Zy(e.color,.55):e.color),u.addColorStop(1,h),t.globalAlpha=l*(c?1:.85),t.fillStyle=u,t.beginPath(),t.roundRect(-r/2,-o/2,r,o,Math.min(o/2,2*s)),t.fill()}streamer(t,e,i,s){let r=e.length*s,o=e.width*s;t.translate(e.x,e.y),t.lineCap="round",t.lineJoin="round",t.strokeStyle=e.color,t.lineWidth=o,t.beginPath();let a=9;for(let l=0;l<=a;l++){let c=l/a,h=Math.sin(c*4.2+i*e.swaySpeed+e.sway)*o*2.4*c,u=c*r;l?t.lineTo(h,u):t.moveTo(h,u)}t.stroke(),t.strokeStyle="rgba(255,255,255,0.34)",t.lineWidth=Math.max(1,o*.28),t.stroke()}glitter(t,e,i,s){let r=e.size*s*(.7+.5*Math.abs(Math.sin(i*e.twinkleSpeed*.5+e.twinkle)));t.translate(e.x,e.y),t.rotate(i*1.3+e.twinkle),t.fillStyle=e.color,t.beginPath(),t.moveTo(0,-r*1.6),t.quadraticCurveTo(r*.2,-r*.2,r*1.6,0),t.quadraticCurveTo(r*.2,r*.2,0,r*1.6),t.quadraticCurveTo(-r*.2,r*.2,-r*1.6,0),t.quadraticCurveTo(-r*.2,-r*.2,0,-r*1.6),t.fill()}state(){return{active:this.active,running:this.running,reduced:!!this.reduced,particles:this.particles.length}}dispose(){this.stop(),this.canvas.remove()}};var ap=[15986922,14936559,14543075,15656923,14869998,15394026],lp=n=>(n=Math.max(0,Math.min(1,n)),n*n*(3-2*n));function cp({dark:n=!1}={}){let t=new he;t.name="surround";let e=[],i=(P,I)=>(e.push({material:P,base:I}),P),s=Zo(1,1,16777215,.4,[[0,.92],[.35,.55],[.72,.14],[1,0]]),r=Zo(1,1,1907222,.24,[[0,.95],[.42,.6],[.78,.12],[1,0]]);s.position.y=.002,r.position.y=.004;let o=new Ht(new hn(40,40),new Us({opacity:.34,color:1775378,depthWrite:!1}));o.rotation.x=-Math.PI/2,o.position.y=.006,o.receiveShadow=!0,o.renderOrder=-1,t.add(s,r,o),i(o.material,.34),i(s.material,.4),i(r.material,.24);let a=20261,l=()=>(a=Math.imul(a,1664525)+1013904223>>>0,a/4294967296),c=new Eo(1,3),h=[];for(let P=0;P<11;P++){let I=P<5,z=Ye(ap[P%ap.length]);i(z,1);let H=new Ht(c,z);H.castShadow=I,H.receiveShadow=!0;let X=I?.07+l()*.07:.045+l()*.055;H.scale.set(X*(.88+l()*.34),X*(.74+l()*.26),X*(.88+l()*.34)),H.rotation.set(l()*3,l()*3,l()*3),t.add(H),h.push({mesh:H,resting:I,size:X,angle:l()*Math.PI*2,radius:I?1.08+l()*.42:1.22+l()*.6,height:I?.02:.18+l()*.85,rate:(l()<.5?-1:1)*(.05+l()*.09),bob:.4+l()*.9,phase:l()*6.28,delay:P*.06,spin:(l()-.5)*.5})}let u=46,d=new Float32Array(u*3),f=Array.from({length:u},()=>({angle:l()*6.28,radius:.35+l()*1.25,height:l(),speed:.04+l()*.08,sway:l()*6.28})),p=new Pe;p.setAttribute("position",new un(d,3));let _=new Er({map:lu(),size:.085,sizeAttenuation:!0,transparent:!0,opacity:.34,depthWrite:!1,toneMapped:!1});i(_,.34);let m=new uo(p,_);m.frustumCulled=!1,t.add(m);let g=2.6,y=0,b=0,x=0,S=0,E=1,C={dark:n},v=1.2;function w(P){C={dark:!!P},s.material.color.set(C.dark?4156812:16774890),r.material.color.set(C.dark?0:1907222),_.color.set(C.dark?12376302:9416904);for(let I of e)I.material.opacity=I.base*E*(I.material===s.material&&C.dark?.55:1)}function A(P,I,z=0){g=Math.max(.6,I),t.position.set(P.x,z,P.z),s.scale.setScalar(g*3.5),r.scale.setScalar(g*1.7),L(0)}function L(){for(let P of h){let I=P.angle+(P.resting?0:y*P.rate),z=g*P.radius,H=P.resting?0:Math.sin(y*P.bob+P.phase)*g*.045;P.mesh.position.set(Math.cos(I)*z,P.height*g+H+(P.resting?P.baseScale.y*.92:0),Math.sin(I)*z);let X=Math.max(1e-4,lp((x-P.delay)/.55)*E);P.mesh.scale.copy(P.baseScale).multiplyScalar(X)}for(let P=0;P<u;P++){let I=f[P],z=(I.height+y*I.speed)%1*g*1.5,H=I.angle+Math.sin(y*.6+I.sway)*.35,X=g*I.radius;d[P*3]=Math.cos(H)*X,d[P*3+1]=z+.03,d[P*3+2]=Math.sin(H)*X}p.attributes.position.needsUpdate=!0}function U(P){let I=Math.min(.25,S?(P-S)/1e3:.016666666666666666);S=P,b=Math.max(0,b-I/v),x=Math.min(1,x+I/1.4);let z=lp(b);if(z<=0&&x>=1)return!1;y+=I*z;for(let H of h)H.resting||(H.mesh.rotation.y+=I*z*H.spin);return L(),!0}for(let P of h)P.baseScale=P.mesh.scale.clone();return w(C),{group:t,update:U,fit:A,setTheme:w,wake(P=1){b=Math.max(b,Math.min(1,P))},calm(P=.3){b=Math.min(b,P)},restart(){x=0,b=1,S=0},finish(){x=1,b=0,S=0,L()},setOpacity(P){if(P!==E){E=P,t.visible=P>.01;for(let I of e)I.material.opacity=I.base*P*(I.material===s.material&&C.dark?.55:1);for(let I of h)I.mesh.scale.copy(I.baseScale).multiplyScalar(Math.max(1e-4,P))}},state:()=>({energy:b,intro:x,opacity:E,pebbles:h.length,motes:u,radius:g}),dispose(){c.dispose(),p.dispose(),o.geometry.dispose();for(let P of e)P.material.map?.dispose?.(),P.material.dispose()}}}var Jy=new us(-1,1,1,-1,0,1),fu=class extends Pe{constructor(){super(),this.setAttribute("position",new Kt([-1,3,0,-1,-1,0,3,-1,0],3)),this.setAttribute("uv",new Kt([0,2,0,0,2,0],2))}},$y=new fu,_c=class{constructor(t){this._mesh=new Ht($y,t)}dispose(){this._mesh.geometry.dispose()}render(t){t.render(this._mesh,Jy)}get material(){return this._mesh.material}set material(t){this._mesh.material=t}};function hp(n,{ink:t=2831429,width:e=1.35,strength:i=.92}={}){let s=new ln(4,4,{samples:4,depthBuffer:!0});s.depthTexture=new Si(4,4);let r=new Dn({uniforms:{tColor:{value:s.texture},tDepth:{value:s.depthTexture},uTexel:{value:new at(1,1)},uNear:{value:.1},uFar:{value:100},uInk:{value:new Gt(t)},uWidth:{value:e},uStrength:{value:i}},vertexShader:`
      varying vec2 vUv;
      void main() { vUv = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }
    `,fragmentShader:`
      uniform sampler2D tColor;
      uniform sampler2D tDepth;
      uniform vec2 uTexel;
      uniform float uNear;
      uniform float uFar;
      uniform vec3 uInk;
      uniform float uWidth;
      uniform float uStrength;
      varying vec2 vUv;
      float viewDepth(vec2 uv) {
        float d = texture2D(tDepth, uv).x;
        return uNear * uFar / (uFar - d * (uFar - uNear));
      }
      void main() {
        vec4 scene = texture2D(tColor, vUv);
        vec2 o = uTexel * uWidth;
        float d0 = viewDepth(vUv);
        // The Laplacian of view depth vanishes across any flat surface, however steeply it is
        // seen, and spikes only where one form passes in front of another.
        float lap = viewDepth(vUv - vec2(o.x, 0.0)) + viewDepth(vUv + vec2(o.x, 0.0))
                  + viewDepth(vUv - vec2(0.0, o.y)) + viewDepth(vUv + vec2(0.0, o.y)) - 4.0 * d0;
        float edge = smoothstep(0.004, 0.018, abs(lap) / d0) * uStrength;
        // The target holds premultiplied colour; un-premultiply so the ink and the output
        // transform both work on straight colour, then put the alpha back.
        vec3 straight = scene.a > 0.0001 ? scene.rgb / scene.a : vec3(0.0);
        float alpha = mix(scene.a, 1.0, edge);
        gl_FragColor = vec4(mix(straight, uInk, edge), alpha);
        #include <colorspace_fragment>
        gl_FragColor.rgb *= alpha;
      }
    `,depthTest:!1,depthWrite:!1,transparent:!1,toneMapped:!1}),o=new _c(r),a=new at,l={calls:0,triangles:0};return{render(c,h){return n.getDrawingBufferSize(a),(s.width!==a.x||s.height!==a.y)&&(s.setSize(a.x,a.y),r.uniforms.uTexel.value.set(1/a.x,1/a.y)),r.uniforms.uNear.value=h.near,r.uniforms.uFar.value=h.far,n.setRenderTarget(s),n.render(c,h),n.setRenderTarget(null),l.calls=n.info.render.calls,l.triangles=n.info.render.triangles,o.render(n),l},setSamples(c){s.samples!==c&&(s.samples=c,s.dispose())},get samples(){return s.samples},setInk(c){r.uniforms.uInk.value.set(c)},setStrength(c){r.uniforms.uStrength.value=c},get strength(){return r.uniforms.uStrength.value},dispose(){s.depthTexture.dispose(),s.dispose(),r.dispose(),o.dispose()}}}var ce=new sc({antialias:!1,alpha:!0,preserveDrawingBuffer:!0});ce.setPixelRatio(Math.min(devicePixelRatio,1.5));ce.setClearColor(0,0);ce.outputColorSpace=Te;ce.toneMapping=Yn;var ta=document.createElement("div");ta.setAttribute("aria-hidden","true");ta.style.cssText="position:absolute;inset:0;pointer-events:none";function yp(n){ta.style.background=n?"radial-gradient(78% 70% at 50% 44%, rgba(86,132,172,.34) 0%, rgba(86,132,172,0) 72%),radial-gradient(125% 105% at 50% 50%, rgba(0,0,0,0) 52%, rgba(0,0,0,.46) 100%),linear-gradient(180deg, rgba(28,36,46,.96) 0%, rgba(15,20,27,.96) 100%)":"radial-gradient(70% 62% at 50% 46%, rgba(255,255,255,.95) 0%, rgba(255,255,255,0) 72%),linear-gradient(180deg, #d9e9f8 0%, #eaf2fa 46%, #fbf3ea 100%)"}ta.style.zIndex="0";ce.domElement.style.position="relative";ce.domElement.style.zIndex="1";document.body.appendChild(ta);document.body.appendChild(ce.domElement);ce.shadowMap.enabled=!0;ce.shadowMap.type=ms;ce.shadowMap.autoUpdate=!1;var Qe=new lo;Qe.add(new Ns(16777215,12898530,.62));var On=new qi(16777215,2.2);On.position.set(-3.4,6.2,4.4);Qe.add(On);On.castShadow=!0;On.shadow.mapSize.set(1024,1024);On.shadow.camera.left=-4.6;On.shadow.camera.right=4.6;On.shadow.camera.top=4.6;On.shadow.camera.bottom=-4.6;On.shadow.camera.near=1;On.shadow.camera.far=20;On.shadow.camera.updateProjectionMatrix();On.shadow.bias=-4e-4;On.shadow.normalBias=.04;On.shadow.radius=2;var Eu=new qi(16777215,.14);Eu.position.set(4,2,-2);Qe.add(Eu);var fe=new an(34,1,.1,100),ye=new fc(fe,ce.domElement);ce.domElement.tabIndex=0;ce.domElement.setAttribute("aria-label","3D \u7535\u8111\u6A21\u578B\uFF0C\u62D6\u52A8\u6216\u65B9\u5411\u952E\u65CB\u8F6C");ce.domElement.addEventListener("keydown",n=>{if(n.key==="Escape"&&Fn.active){n.preventDefault(),window.chrome?.webview?.postMessage({type:"dismissFocus",requestId:Fn.requestId});return}let t={ArrowLeft:[-12,0],ArrowRight:[12,0],ArrowUp:[0,-12],ArrowDown:[0,12]};t[n.key]&&(n.preventDefault(),Cu({type:"drag",dx:t[n.key][0],dy:t[n.key][1]}))});ye.enablePan=!1;ye.enableDamping=!0;ye.dampingFactor=.12;ye.enableZoom=!1;ye.minPolarAngle=.15;ye.maxPolarAngle=Math.PI*.75;ye.addEventListener("change",We);ye.addEventListener("start",()=>{Rn=null,Cn=!1,window.chrome?.webview?.postMessage({type:"autoStopped"})});var yu=!0,vp=0,up=2,pu=0,mu=0,Es=0,Vr=!1,Ec=0,Hn=!1,je,Cn=!1,dp=0,te={},An=!1,gu=0,vu="",Rn=null,Tu=null,ea=null,Ws=!1,me=null,si=!1,Nn=0,mi=null,xc=null,Ko=0,Mu=!1,Mp=0,Hr=0,vc=0,Su=0,yc=fe.clone(),Jo=new Map,Gr=1,gi=null,Sp=1100,fp=0,Mc=1,Xs=[],jo=[],Qo=[],Gs=4,bp=new br({color:9746901,transparent:!0,opacity:.82}),Ky=new br({color:6806015,transparent:!0,opacity:.95}),Wr=document.createElementNS("http://www.w3.org/2000/svg","svg");Wr.setAttribute("viewBox","0 0 1000 1000");Wr.setAttribute("preserveAspectRatio","none");Wr.style.cssText="position:absolute;inset:0;width:100%;height:100%;pointer-events:none";document.body.append(Wr);function We(){!Es&&!Vr&&(Es=requestAnimationFrame(Qy))}function wu(){let n={};for(let[t,e]of Object.entries(bs)){let i=e.getWorldPosition(new D).project(fe);n[t]=[(i.x+1)/2,(1-i.y)/2]}return n}function jy(n){if(te.embedded||!te.connectors){Wr.innerHTML="";return}Wr.innerHTML=Object.entries(n).filter(([t])=>te.labels?.includes(t)).map(([t,[e,i]])=>{let s=te.starts?.[t];return s?`<line x1="${s[0]*1e3}" y1="${s[1]*1e3}" x2="${e*1e3}" y2="${i*1e3}" stroke="#69c6e4" stroke-width="2.3" opacity=".7"/>`:""}).join("")}function Qy(n){if(Es=0,Vr||!ve||document.hidden||Mu)return;let t=gu?(n-gu)/1e3:1/60,e=Math.min(.25,t);gu=n,up>0&&t<1&&(pu+=t,pu>=1.2&&(mu=t>.034?mu+1:0,pu=0,mu>=2&&(up=0,qs.setSamples(0),ce.setPixelRatio(1),Xr())));let i=te.inspection?Oi.active?28:4:8;if(Gs+=(i-Gs)*(1-Math.exp(-e*2.4)),!Ws&&(!te.inspection||!An)){for(let p of Xs)p.rotation.z-=e*Gs;if(!An)for(let{rotor:p,rate:_}of jo)p.rotation.z-=e*Gs*_}for(let p of Qo)p.opacity=!te.inspection||An?0:Math.max(0,(Gs-4)/24)*.16;if(Hn){let p=An?1:Math.min(1,(n-Ec)/1500),_=1-Math.pow(1-p,3);je&&(je.rotation.x=Math.PI/2-(Math.PI/2+.19)*_),ve.rotation.y=.45*(1-_),ri.opacity=te.laptop===!1?Math.max(0,(p-.35)/.65):Math.max(0,(p-.45)/.55),Ky.opacity=te.laptop===!1?_:.95,p===1&&(Hn=!1,setTimeout(()=>{Au(!1),window.chrome?.webview?.postMessage({type:"booted"})},0))}if(Rn){let p=Rn;cu(fe.position,p.velocity,p.to,e,9),cu(ye.target,p.targetVelocity,p.target,e,9),fe.lookAt(ye.target),p.to.distanceTo(fe.position)<.002&&p.target.distanceTo(ye.target)<.002&&p.velocity.length()<.02&&p.targetVelocity.length()<.02&&(fe.position.copy(p.to),ye.target.copy(p.target),fe.lookAt(ye.target),Rn=null)}let s=Fn.update(n,e);(Hn||Cn||Rn||s||Oi.active||mi||gi)&&Bi.wake(An?0:1);let o=Fn.active?0:1-Nn;Mc+=(o-Mc)*(1-Math.exp(-e*7)),Bi.setOpacity(Mc);let a=An?!1:Bi.update(n);ye.autoRotate=Cn&&!Hn&&!Fn.active,ye.autoRotateSpeed=.5,Fn.active||ye.update();let l=!1;if(me&&(si||Nn>0)&&(l=me.update(n)),mi){let p=mi,_=An?1:Math.min(1,(n-p.start)/Sp),m=_*_*_*(10+_*(-15+6*_));Nn=ke.lerp(p.from,p.to,m),_===1&&(mi=null,si||(me.scene.visible=!1))}if(gi){let p=gi,_=An?1:Math.max(0,Math.min(1,(n-p.start)/p.duration)),m=_*_*_*(10+_*(-15+6*_));Sc(ke.lerp(p.from,p.to,m)),_===1&&(gi=null)}Qe.children.filter(p=>p.isLight).forEach(p=>{Nn>0?(p.userData.inspectionIntensity??=p.intensity,p.intensity=p.userData.inspectionIntensity*(1-Nn)):p.userData.inspectionIntensity!==void 0&&(p.intensity=p.userData.inspectionIntensity,delete p.userData.inspectionIntensity)});let c=fe;if(me&&Nn>0&&(me.setLightWeight(Nn),yc.copy(fe),yc.position.lerpVectors(fe.position,me.camera.position,Nn),yc.lookAt(ye.target.clone().lerp(me.targetPoint,Nn)),c=yc),(Oi.active||Xs.length)&&!Ws&&!Rn&&!Hn&&!mi&&!si&&!Cn&&!Fn.active&&!s&&!gi&&!l&&!a&&n-fp<(An?250:1e3/(te.inspection?24:30))){We();return}fp=n,(yu||Hn||mi||gi||s||l)&&(ce.shadowMap.needsUpdate=!0,yu=!1),Qe.updateMatrixWorld(!0),fe.updateMatrixWorld(!0);let u=si?{}:wu();Oi.update(n,u,An),qs.setStrength(.92*Gr*(1-Nn)),vp=qs.render(Qe,c).calls,jy(u);let d=JSON.stringify(u),f=Ys.update(n);!te.inspection&&n-dp>32&&d!==vu&&(dp=n,vu=d,window.chrome?.webview?.postMessage({type:"anchors",anchors:u})),(Hn||Cn||!Ws&&!si&&Xs.length&&(!te.inspection||!An)||s||Rn||Oi.active||mi||gi||l||f||a)&&We()}function Sc(n){if(!(!ve||n===Gr)){Gr=n,ve.visible=n>0,n<1&&!Jo.size&&ve.traverse(t=>{for(let e of t.material?Array.isArray(t.material)?t.material:[t.material]:[])Jo.has(e)||Jo.set(e,{opacity:e.opacity,transparent:e.transparent})});for(let[t,e]of Jo){let i=n<1||e.transparent;t.transparent!==i&&(t.transparent=i,t.needsUpdate=!0),t.opacity=e.opacity*n}n===1&&Jo.clear()}}function Au(n=!1){if(!ve)return;qs.setStrength(.92*Gr),qs.render(Qe,fe);let t={type:"rendered",anchors:wu()};return n&&(t.image=ce.domElement.toDataURL("image/png")),window.chrome?.webview?.postMessage(t),window.lastResult=t,t}function Xr(){let n=innerWidth||720,t=innerHeight||690,e=performance.now()<Mp,i=e?Math.max(Hr,n):n,s=e?Math.max(vc,t):t;(i!==Hr||s!==vc)&&(ce.setSize(i,s,!1),Hr=i,vc=s),ce.domElement.style.width=n+"px",ce.domElement.style.height=t+"px",fe.aspect=n/t,fe.fov=te.inspection?34:ke.radToDeg(2*Math.atan(Math.tan(34*Math.PI/360)*t/360)),fe.updateProjectionMatrix(),me?.resize(n,t),te.inspection&&ve&&!Fn.active&&!ea&&(Ws?Pp():Rp()),We()}addEventListener("resize",Xr);Xr();var $n=Ye(16513008),Re=Ye(12439784),Zi=Ye(11849200),Ze=Ye(9414342),$o=Ye(10215672,{emissive:3519198,emissiveIntensity:.6}),Se=Ye(11453404),tv=Ye(14083318),Ep=Ye(10272989),bc=Ye(11127780),pp=Ye(15784358),mp=Ye(16317180),bu=Ye(10479821),ev=Ye(16632230),$b=Ye(13353716),Bi=cp();Qe.add(Bi.group);var qs=hp(ce,{ink:2831429,width:1.35,strength:.92}),ve,bs={},ri,Fn=new pc({scene:Qe,camera:fe,controls:ye,canvas:ce.domElement,getModel:()=>ve,getMarker:n=>bs[n]||bs.\u4E3B\u677F,getScreenTexture:()=>ri?.map,reduced:()=>An,requestFrame:We,prepareObject:nv,post:n=>window.chrome?.webview?.postMessage(n),restoreAuto:n=>{Cn=n}}),Oi=new mc(()=>ri,On,Eu),Ys=new gc;async function nv(n){let t=new he,e=[],i=new Set;t.scale.setScalar(1e-5),t.position.copy(ve.position),t.add(n),Qe.add(t),n.traverse(s=>{if(s.isMesh){e.push([s,s.frustumCulled]),s.frustumCulled=!1;for(let r of Array.isArray(s.material)?s.material:[s.material])for(let o of Object.values(r))o?.isTexture&&i.add(o)}});try{for(let s of i)ce.initTexture(s);await ce.compileAsync(n,fe,Qe),qs.render(Qe,fe)}finally{Qe.remove(t),t.remove(n);for(let[s,r]of e)s.frustumCulled=r;n.updateMatrixWorld(!0)}}function iv(n,t,e,i,s,r,o){let a=new Ht(new hn(t,e),o);return a.position.set(i,s,r),n.add(a),a}function Me(n,t,e,i,s){let r=new qe;r.position.set(e,i,s),t.add(r),bs[n]=r}function sv(n,t,e,i,s,r,o){let a=new Ti(Q(t,e,i),10),l=a.attributes.position,c=a.attributes.uv;for(let u=0;u<c.count;u++)c.setXY(u,l.getX(u)/t+.5,l.getY(u)/e+.5);let h=new Ht(a,ri);h.position.set(s,r,o),n.add(h)}function _u(n,t,e,i,s){let r=Ie(n,[[s*.6,.001],[s*.64,.005],[s*.89,.005],[s,.002],[s,0],[s*.6,0],[s*.6,.001]],t,e,i,Se,32);r.rotation.x=Math.PI/2;let o=new Ht(new wi(s*.62,24,12),Ep);o.scale.z=.31,o.position.set(t,e,i+.001),n.add(o)}function Tp(n,t,e,i,s,r,o=!1){let a=t-(o?.108:.062),l=a/(o?1.6:16/9),c=s+(o?-.008:.009),h=r+(o?.02:.03),u=Q(t,e,o?.077:.048);Pt(n,u,o?.036:.049,i,s,r,$n,o?.004:.0045,12),o||cc(n,t,i,s,r,{shell:Re,dark:Ze,metal:$n,trim:Se,portBlue:bc}),Pt(n,Q(t-(o?.02:.03),e-.019,o?.06:.035),.008,i,s,h,Re,.002,10);let d=Q(t-(o?.048:.033),e-(o?.036:.024),o?.049:.026);if(Pt(n,d,.004,i,s,h+.006,Ze,.001,12),sv(n,a,l,o?.035:.012,i,c,h+.012),o){let p=s+e/2-.027;Pt(n,Q(.196,.035,.018),.002,i,p,h+.014,Zi,.001,9),_u(n,i,p,h+.017,.013),_u(n,i+.047,p,h+.017,.0085),Pt(n,Q(.038,.007,.0035),.002,i-.028,s+e/2-.009,h+.016,Se,5e-4,6);for(let _=0;_<3;_++)ht(n,.002,.004,9e-4,i-.035+_*.006,s+e/2-.009,h+.0175,Ze);for(let _ of[-.119,.107])Wt(n,.0031,.001,i+_,p,h+.0132,Se,14).rotation.x=Math.PI/2;return p}let f=s+e/2+.054;Pt(n,Q(.196,.066,.027),.079,i,f,r+.028,Re,.0045,12),Pt(n,Q(.172,.049,.022),.006,i,f,r+.071,Ze,.002,10),_u(n,i,f,r+.077,.021);for(let p of[-.063,.063])for(let _=0;_<3;_++)Wt(n,.002,.001,i+p,f-.006+_*.005,r+.076,Se,9).rotation.x=Math.PI/2;return ht(n,.089,.025,.092,i,s+e/2+.001,r-.011,Zi,.007),ht(n,.073,.062,.018,i,s+e/2-.024,r-.059,Re,.006).rotation.x=.24,Wt(n,.014,.094,i,s+e/2+.014,r-.03,Se,24).rotation.z=Math.PI/2,ht(n,.019,.004,.003,i+t*.44,s-e/2+.012,h+.012,$o,.001),f}var rv=[..."1234567890"].map(n=>[n,1]),xu=n=>[...n].map(t=>[t,1]),gp=[[["esc",1],...Array.from({length:12},(n,t)=>["F"+(t+1),1]),["del",1.5]],[["~",1],...rv,["-",1],["=",1],["\u232B",1.5]],[["tab",1.35],...xu("QWERTYUIOP[]"),["\\",1.15]],[["caps",1.55],...xu("ASDFGHJKL;'"),["enter",1.95]],[["shift",1.95],...xu("ZXCVBNM,./"),["shift",2.55]],[["ctrl",1.3],["fn",1],["\u229E",1],["alt",1.1],["",5.2],["alt",1.1],["\u2190",.9],[`\u2191
\u2193`,1],["\u2192",1]]];function wp(n,t,e,i,s,r,o,a=!1){let l=document.createElement("canvas");l.width=1024,l.height=512;let c=l.getContext("2d");c.textAlign="center",c.textBaseline="middle",c.fillStyle="#56616d";let h=new cn(l);h.colorSpace=Te,h.anisotropy=Math.min(4,ce.capabilities.getMaxAnisotropy());let u=new en({map:h,transparent:!0,toneMapped:!1,depthWrite:!1});u.userData.ownsMap=!0;let d=a?i:i*.846,f=t-(i-d)/2,p=a?[.76,1,1,1,1,1]:[.88,1,1,1,1,1],_=s/p.reduce((S,E)=>S+E,0),m=e-s/2,g=a?gp:[...gp.slice(0,-1),[["ctrl",1.25],["\u229E",1.25],["alt",1.25],["",6.25],["alt",1.25],["fn",1.25],["ctrl",1.25]]],y=(S,E,C,v,w,A,L)=>{let U=C%16,P=Math.floor(C/16);c.font=(S.length>2?"19":"25")+"px Segoe UI, sans-serif",c.fillText(S,U*64+32,P*36+(E?25:18),57),E&&(c.font="11px Segoe UI, sans-serif",c.fillText(E,U*64+32,P*36+8,51));let I=iv(n,A,L,v,r+o+(a?5e-4:.003),w,u);I.rotation.x=-Math.PI/2;let z=I.geometry.attributes.uv;for(let H=0;H<z.count;H++)z.setXY(H,(U*64+z.getX(H)*64)/1024,1-(P*36+(1-z.getY(H))*36)/512)},b=new fn({color:13489114,roughness:.64}),x=(S,E,C,v,w)=>{let A=a?1:1+.028*(2-w),L=vt(n,S,E,a?.017:.016,o-.005,C,r+o/2-.001,v,Zi,.0025,4),U=L.geometry.attributes.position;for(let P=0;P<U.count;P++){let I=ke.clamp(U.getZ(P)/o+.5,0,1),z=(a?.004:.015)*I,H=(a?.005:.014)*I,X=U.getY(P),rt=a?0:(w-2)*.016;U.setXYZ(P,U.getX(P)*(1-z/S),X*(1-H/E),U.getZ(P)*A+X*rt)}if(L.geometry.computeVertexNormals(),!a&&(ht(n,Math.min(.058,S*.64),.016,.052,C,r-.007,v,b,.002),S>.18))for(let P of[-.29,.29])ht(n,.033,.011,.046,C+P*S,r-.008,v,Se,.002)};for(let[S,E]of g.entries()){let C=p[S]*_,v=d/E.reduce((A,[,L])=>A+L,0),w=f-d/2;for(let[A,[L,U]]of E.entries()){let P=v*U,I=w+P/2,z=m+C/2,H=L.includes(`
`),X=L.split(`
`);w+=P;for(let[rt,J]of X.entries()){let tt=(C-.019)/X.length,et=z+(H?(rt-.5)*tt:0),Lt=P-.022,Ct=tt-(H?.009:.002);if(x(Lt,Ct,I,et,S),!J)continue;let se=S*32+A*2+rt,ee=["~","!","@","#","$","%","^","&","*","(",")","_","+"][A],re=S===1&&A>0&&A<13?ee:null;y(!a&&S===0&&J==="del"?"ins":J,re,se,I,et,Math.min(P-.032,v*.84),tt*.79)}}m+=C}if(!a){let S=t+i*.425,E=e+s*.293,C=[["del",-.055,-.294],["home",.055,-.294],["pgup",-.055,-.2],["pgdn",.055,-.2],["\u2191",0,-.014],["\u2190",-.093,.079],["\u2193",0,.079],["\u2192",.093,.079]];for(let[v,[w,A,L]]of C.entries())x(.083,.079,S+A,E+L,v<4?1:4),y(w,null,192+v,S+A,E+L,.072,.06)}}function ov(n){let t=new he;t.position.set(-1.03,0,1.04),n.add(t);let e=vt(t,2.224,.7,.073,.037,0,.034,0,$n,.006,9),i=e.geometry.attributes.position;for(let a=0;a<i.count;a++){let l=ke.clamp((i.getY(a)+.35)/.7,0,1),c=ke.clamp(i.getZ(a)/.037+.5,0,1);i.setZ(a,i.getZ(a)+l*c*.063)}e.geometry.computeVertexNormals();let s=new he;s.position.y=.086,s.rotation.x=.091,t.add(s);let r=Q(2.203,.686,.063);r.holes.push(Q(2.115,.612,.04,0,0,new jt)),Pt(s,r,.014,0,0,0,Se,.003,7).rotation.x=-Math.PI/2,vt(s,2.112,.611,.04,.007,0,-.003,0,Re,.001,8),wp(s,0,0,2.1,.603,.015,.041);for(let a of[-1.052,1.052])for(let l of[-.292,.292])Wt(s,.0095,.003,a,.0075,l,$n,16),ht(s,.013,.0012,.002,a,.0094,l,Ze).rotation.y=.72;Ie(s,[[0,.004],[.032,.004],[.038,.009],[.038,.028],[.031,.032],[0,.032]],.947,.008,-.244,Se,36);for(let a=0;a<24;a++){let l=a*Math.PI/12;ht(s,.003,.015,.003,.947+Math.cos(l)*.038,.026,-.244+Math.sin(l)*.038,Re).rotation.y=-l}let o=Q(.078,.03,.012);o.holes.push(Q(.055,.019,.008,0,0,new jt)),Pt(t,o,.006,-.794,.089,-.35,Se,0,6).rotation.y=Math.PI,ht(t,.048,.011,.006,-.794,.089,-.347,Ze,.002),ht(t,.035,.004,.006,-.794,.089,-.354,Re,.001);for(let a of[-.887,.887])for(let l of[-.244,.232])vt(t,.212,.085,.039,.012,a,.012,l,Zi,.002,7);return pn(s),pn(t),t}function av(n,t,e,i,s,r){let o=t*1.65,a=.09,l=Q(i+.024,s+.015,r==="c"?.021:.009),c=Q(i,s,r==="c"?s/2:.006,0,0,new jt);l.holes.push(c);let h=Pt(n,l,.009,o,a,e,Se,.0014,10);h.rotation.y=t*Math.PI/2;let u=Pt(n,Q(i-.003,s-.002,r==="c"?.015:.005),.004,o-t*.01,a,e,Ze,0,10);if(u.rotation.y=t*Math.PI/2,r==="card"){ht(n,.008,.005,i*.73,o-t*.005,a-.006,e,Re,.001);return}let d=r==="c"?.007:.011,f=a+(r==="c"?0:-.007);ht(n,.013,d,i*.75,o-t*.001,f,e,r==="a"?bc:Zi,.0015);let p=r==="c"?12:r==="video"?9:4,_=i*.66/p;for(let m=0;m<p;m++){let g=e+(m-(p-1)/2)*_;ht(n,.01,.0016,_*.48,o-t*.003,f+d/2+.001,g,pp),(r==="c"||r==="video")&&ht(n,.01,.0016,_*.48,o-t*.003,f-d/2-.001,g,pp)}}function lv(){let n=new he,t=Q(3.306,2.182,.112);t.holes.push(Q(2.93,1.013,.042,0,.332,new jt)),t.holes.push(Q(1.491,.647,.062,0,-.548,new jt));for(let c of[-1,1])for(let h=0;h<3;h++)for(let u=0;u<34;u++)Oe(t,.0053,c*(1.514+h*.022),.826-u*.027);let e=Pt(n,t,.014,0,.127,0,$n,.0028,7);e.rotation.x=-Math.PI/2;let i=vt(n,3.264,2.144,.103,.074,0,.079,0,Se,.006,11),s=Q(3.258,2.144,.107);for(let c of[-1,1])for(let h=0;h<20;h++)for(let u of[.537,.742]){let d=c*(.333+h*.052);s.holes.push(Q(.025,.125,.012,d,u,new jt))}let r=Pt(n,s,.023,0,.03,0,$n,0,5);r.rotation.x=-Math.PI/2;for(let[c,h]of[[i,.5],[r,1]]){let u=c.geometry.attributes.position;for(let d=0;d<u.count;d++){let f=ke.clamp((1.08-u.getY(d))/2.16,0,1),p=c===i?Math.max(0,.5-u.getZ(d)/.074):1;u.setZ(d,u.getZ(d)+.03*f*h*p)}c.geometry.computeVertexNormals()}vt(n,2.919,1.004,.039,.006,0,.119,-.332,Re,.001,9),wp(n,0,-.333,2.865,.946,.123,.02,!0),vt(n,1.488,.645,.06,.004,0,.123,.548,Ze,.001,10),vt(n,1.469,.624,.056,.01,0,.128,.548,tv,.0018,12);for(let c of[-1,1]){vt(n,.087,.934,.034,.002,c*1.536,.123,-.38,Ze,5e-4,7);for(let h=0;h<34;h++)ht(n,.066,.0014,.003,c*1.536,.125,-.826+h*.027,bu);for(let[h,u]of[[-.906,.008],[.78,.027]]){vt(n,.46,.066,.033,.018,c*1.025,u,h,bu,.003,8),vt(n,.43,.048,.023,.003,c*1.025,u-.01,h,Re,.001,6);for(let d=0;d<12;d++)ht(n,.003,.0015,.03,c*1.025+(d-5.5)*.031,u-.012,h,Se).rotation.y=.25}for(let h of[-.92,-.02,.87]){let u=.017+.03*(1.08+h)/2.16;Wt(n,.026,.003,c*1.46,u,h,Se,20),Wt(n,.018,.003,c*1.46,u-.0025,h,$n,18);for(let d of[.72,.72+Math.PI/2])ht(n,.019,.0012,.0031,c*1.46,u-.0042,h,Ze).rotation.y=d}vt(n,1.079,.356,.04,.002,c*.823,.045,-.638,Ze,0,5);for(let h=0;h<20;h++){let u=c*(.333+h*.052);ht(n,.02,.003,.292,u,.043,-.641,Zi);for(let d of[-.711,-.563])ht(n,.02,.003,.003,u,.041,d,Se)}for(let h of[.55,1.35]){let u=Wt(n,.016,.003,c*h,.013,-.965,Se,16);u.rotation.z=.006;for(let d of[0,Math.PI/3,Math.PI*2/3])ht(n,.015,.001,.003,c*h,.011,-.965,Ze).rotation.y=d}ht(n,.002,.003,1.778,c*1.634,.061,-.004,Re)}for(let[c,h,u,d,f]of[[-1,-.67,.094,.038,"c"],[-1,-.475,.094,.038,"c"],[-1,-.222,.172,.052,"video"],[1,-.591,.149,.047,"a"],[1,-.378,.094,.038,"c"],[1,.081,.231,.024,"card"]])av(n,c,h,u,d,f);let o=Ie(n,[[.016,-.007],[.025,-.007],[.029,-.003],[.028,.004],[.017,.004],[.016,-.007]],1.65,.087,-.16,Se,32);o.rotation.z=-Math.PI/2,Wt(n,.016,.004,1.639,.087,-.16,Ze,24).rotation.z=Math.PI/2;for(let c of[-1.01,1.01])Wt(n,.035,.45,c,.137,-1.038,Se,36).rotation.z=Math.PI/2;Wt(n,.03,1.58,0,.137,-1.039,Re,36).rotation.z=Math.PI/2;let a=Q(2.51,.043,.014);for(let c=0;c<42;c++)a.holes.push(Q(.034,.019,.007,(c-20.5)*.055,0,new jt));Pt(n,a,.01,0,.086,-1.094,Re,0,4).rotation.y=Math.PI,ht(n,2.428,.022,.006,0,.086,-1.079,Ze,.002);for(let c=0;c<42;c++)ht(n,.006,.017,.014,(c-20.5)*.055,.086,-1.084,Se).rotation.y=.27;for(let c of[-1.23,-.78,.78,1.23])Wt(n,.035,.022,c,.137,-1.038,$n,24).rotation.z=Math.PI/2,Wt(n,.031,.024,c,.137,-1.038,Re,22).rotation.z=Math.PI/2;ht(n,.44,.012,.013,0,.105,1.085,Se,.004),je=new he,je.position.set(0,.143,-1.039),je.rotation.x=-.19,n.add(je);let l=Tp(je,3.31,2.06,0,1.03,0,!0);return Me("\u663E\u793A\u5668\u4E2D\u5FC3",je,0,1.03,.04),Me("\u626C\u58F0\u5668",n,1.53,.137,-.4),Me("\u6444\u50CF\u5934",je,0,l,.03),Me("\u952E\u76D8",n,0,.145,-.35),Me("\u6563\u70ED",n,0,.138,-.8),Me("\u663E\u793A\u5668",je,-.65,1.22,.04),Me("\u5904\u7406\u5668",n,-.72,.149,-.44),Me("\u5185\u5B58",n,.82,.149,-.44),Me("\u663E\u5361",n,.48,.149,-.06),Me("\u786C\u76D8",n,-1.1,.138,.5),Me("\u7535\u6C60",n,.92,.138,.66),Me("\u4E3B\u677F",n,0,.149,-.1),Me("BIOS",n,.1,.149,-.4),Me("\u7CFB\u7EDF",je,.7,.5,.04),Me("NPU",n,-.4,.149,-.5),Me("\u58F0\u5361",n,1.65,.087,-.16),Me("\u7F51\u5361",n,1.6,.087,-.35),pn(n),pn(je),fe.position.set(3.55,2.6,5.35),ye.target.set(0,.96,0),fe.lookAt(ye.target),n}function cv(){let n=new he,t=new he;t.position.set(-1.32,0,-.08),n.add(t),vt(t,.94,.63,.098,.031,0,.035,.015,Se,.009,11),vt(t,.81,.49,.078,.014,0,.02,.015,Ze,.005,10);let e=Q(.149,1.355,.041);e.holes.push(Q(.067,.192,.031,0,-.294,new jt)),Pt(t,e,.133,0,.747,-.219,$n,.006,7),ht(t,.14,.373,.025,0,1.092,-.293,Se,.009),ht(t,.325,.243,.095,0,1.403,-.228,Re,.041),Wt(t,.047,.237,0,1.411,-.258,Se,24).rotation.z=Math.PI/2;let i=Tp(t,2.64,1.512,0,1.62,-.08);Me("\u663E\u793A\u5668",t,-.45,1.67,.02),Me("\u663E\u793A\u5668\u4E2D\u5FC3",t,0,1.62,-.026),Me("\u6444\u50CF\u5934",t,0,i,.021),Me("\u952E\u76D8",n,-1.03,.1,1.04),pn(t);let s=new he;s.position.set(1.38,0,-.17),n.add(s);let r=Q(1.034,2.288,.044);Oe(r,.306,-.13,1.837-1.236),r.holes.push(Q(.155,.77,.017,.357,1.698-1.236,new jt)),r.holes.push(Q(.455,.177,.011,-.132,1.11-1.236,new jt)),r.holes.push(Q(.559,.251,.019,-.037,.253-1.236,new jt));for(let u=0;u<6;u++)r.holes.push(Q(.451,.039,.006,-.132,.663+u*.06-1.236,new jt));Pt(s,r,.048,0,1.236,-.765,Re,0,7);let o=Q(1.034,1.57,.066);for(let u=0;u<16;u++)for(let d of[-1,1])o.holes.push(Q(.019,.295,.0095,-.352+u*.047,.175+d*.16,new jt));let a=Pt(s,o,.033,0,2.406,0,Re,.004,8);a.rotation.x=-Math.PI/2,ht(s,1.05,.075,1.58,0,.079,0,Re,.029),ht(s,.055,2.31,1.54,.492,1.235,0,Re,.023);for(let u of[-.74,.741])ht(s,.06,2.26,.092,-.499,1.234,u,Re,.026);for(let u of[.148,2.324])ht(s,.055,.084,1.48,-.496,u,0,Re,.026);ht(s,.019,2.096,1.38,-.532,1.234,0,new Rr({color:8105162,roughness:.24,transparent:!0,opacity:.11,depthWrite:!1}),.006);for(let u of[.216,2.25])for(let d of[-.64,.64]){Wt(s,.029,.006,-.543,u,d,Zi,24).rotation.z=Math.PI/2,Wt(s,.019,.011,-.55,u,d,Se,20).rotation.z=Math.PI/2,Wt(s,.012,.005,-.557,u,d,$n,18).rotation.z=Math.PI/2;for(let f of[0,Math.PI/3,Math.PI*2/3])ht(s,.001,.015,.003,-.56,u,d,Ze).rotation.x=f}Wf(s,{edge:Re,trim:Se,dark:Ze,aluminum:$n,portBlue:bc,accent:$o,fanBlade:mp},jo,Qo);for(let u of[-.352,.352])for(let d of[-.552,.552]){vt(s,.174,.196,.042,.016,u,.041,d,Se,.004,9),vt(s,.151,.174,.032,.07,u,-.001,d,ev,.008,8),vt(s,.137,.157,.025,.006,u,-.039,d,Ze,.001,7);for(let f=0;f<7;f++)ht(s,.105,.003,.006,u,-.042,d+(f-3)*.019,Re)}for(let u=0;u<22;u++)ht(s,.68,.005,.005,0,2.382,-.486+u*.028,Se,.001);for(let[u,d,f,p]of[[.025,.08,.041,!1],[.135,.08,.041,!1],[.232,.058,.03,!0]]){let _=Q(d,f,p?.014:.006);_.holes.push(Q(d-.013,f-.01,p?.01:.004,0,0,new jt)),Pt(s,_,.006,u,2.432,.52,Se,0,5).rotation.x=-Math.PI/2,ht(s,d-.016,.003,f-.012,u,2.427,.52,Ze),ht(s,d*.65,.003,f*.28,u,2.43,.52,p?Re:bc)}Wt(s,.055,.011,.37,2.433,.52,Se,30),Wt(s,.043,.012,.37,2.437,.52,Re,28),Wt(s,.015,.002,.37,2.444,.52,$o,20),Ie(s,[[.01,0],[.018,0],[.018,.006],[.011,.006],[.01,0]],-.082,2.428,.52,Se,20);let l=Q(1.02,2.268,.052);for(let u=0;u<3;u++)Oe(l,.317,0,.604+u*.65-1.237);Pt(s,l,.044,0,1.237,.806,Re,.006,16);let c=new Rr({color:7181482,roughness:.26,transparent:!0,opacity:.055,depthWrite:!1}),h=Vs(.274,.022,7);for(let u=0;u<3;u++){let d=.604+u*.65,f=.858,p=Q(.641,.609,.037);Oe(p,.28);for(let b of[-.276,.276])for(let x of[-.26,.26])Oe(p,.014,b,x);Pt(s,p,.053,0,d,f-.035,bu,.002,18);let _=new Ht(new Ls(.28,72),c);_.position.set(0,d,f-.092),s.add(_);for(let b=0;b<4;b++){let x=b*Math.PI/2+Math.PI*.25,S=ht(s,.245,.017,.016,Math.cos(x)*.161,d+Math.sin(x)*.161,f-.069,Re,.004);S.rotation.z=x}Wt(s,.06,.026,0,d,f-.064,Zi,28).rotation.x=Math.PI/2;let m=new Ht(new Ai(.291,.011,10,64),$o);m.position.set(0,d,f+.022),s.add(m);for(let b of[-.276,.276])for(let x of[-.26,.26]){Wt(s,.013,.013,b,d+x,f-.003,$n,18).rotation.x=Math.PI/2;let S=ht(s,.013,.003,.002,b,d+x,f+.0045,Ze);S.rotation.z=b*3+x}let g=new he;g.position.set(0,d,f+.024),s.add(g),Xs.push(g),g.add(new Ht(h.clone(),mp)),Wt(g,.072,.035,0,0,.004,Re,30).rotation.x=Math.PI/2,Wt(g,.044,.007,0,0,.024,Se,28).rotation.x=Math.PI/2;let y=new en({color:14214381,transparent:!0,opacity:0,depthWrite:!1});Qo.push(y);for(let b of[.12,.24]){let x=new Ht(h.clone(),y);x.rotation.z=b,x.position.z=.003,g.add(x)}pn(g)}return h.dispose(),ov(n),Yf(n,.46,1.1,{edge:Re,keys:Zi,dark:Ze,aluminum:$n,trim:Se,lens:Ep,accent:$o}),pn(n),pn(s),Me("\u5904\u7406\u5668",s,.066,1.731,-.19),Me("\u5185\u5B58",s,.201,1.746,.278),Me("\u663E\u5361",s,-.389,1.152,.15),Me("\u786C\u76D8",s,.315,1.331,.154),Me("\u4E3B\u677F",s,.37,1.31,-.2),Me("BIOS",s,.352,.806,.388),Me("\u7CFB\u7EDF",t,.7,1.15,.02),Me("NPU",s,.2,1.7,.05),Me("\u58F0\u5361",s,.25,2.44,.52),Me("\u7F51\u5361",s,-.5,1.8,-.7),Me("\u6563\u70ED",s,0,1.254,.883),fe.position.set(-3.95,2.75,5.55),ye.target.set(0,1.1,.15),fe.lookAt(ye.target),n}async function Ru(n={}){if(Ws=!1,Ys.stop(),Mc=1,Bi.setOpacity(1),Sc(1),gi=null,++Ko,mi=null,si=!1,Nn=0,ye.enabled=!0,me&&(me.setActive(!1),me.scene.visible=!1),Oi.setActive(!1),Fn.close(!0),te=n,Vr=!1,Hn=!1,Xs.length=0,jo.length=0,Qo.length=0,Gs=4,vu="",Xr(),qr.style.display=te.embedded?"none":"flex",ve){Qe.remove(ve);let i=new Set;ve.traverse(s=>{s.geometry?.dispose(),s.isMesh&&s.material!==ri&&i.add(s.material)});for(let s of i)s.userData.ownsMap&&s.map.dispose(),s.dispose()}ri?.map?.dispose(),ri?.dispose(),bs={},je=null;let t;if(te.wallpaper)try{t=await new Ao().loadAsync(te.wallpaper),t.colorSpace=Te}catch{te.wallpaper=null}if(!t){let i=document.createElement("canvas");i.width=768,i.height=480;let s=i.getContext("2d"),r=s.createLinearGradient(0,480,768,0);r.addColorStop(0,"#4f9be0"),r.addColorStop(.55,"#8cc4ee"),r.addColorStop(1,"#f7d9c4"),s.fillStyle=r,s.fillRect(0,0,768,480),s.fillStyle="rgba(255,255,255,.2)",s.beginPath(),s.ellipse(180,480,320,150,0,0,7),s.fill(),s.beginPath(),s.ellipse(610,490,360,175,0,0,7),s.fill(),s.fillStyle="#ffffff",s.beginPath(),s.roundRect(150,92,468,292,18),s.fill(),s.fillStyle="#3f7fc4",s.beginPath(),s.roundRect(150,92,468,38,[18,18,0,0]),s.fill(),s.fillStyle="#ffd166",s.beginPath(),s.arc(177,111,6,0,7),s.fill(),s.fillStyle="#ef7d6c",s.beginPath(),s.arc(199,111,6,0,7),s.fill(),s.fillStyle="#7fe0b6",s.beginPath(),s.arc(221,111,6,0,7),s.fill(),s.fillStyle="#c5d6e8";for(let o=0;o<5;o++)s.beginPath(),s.roundRect(176,150+o*42,150,26,8),s.fill();s.fillStyle="#e6eff8",s.beginPath(),s.roundRect(346,150,246,210,12),s.fill(),s.fillStyle="rgba(255,255,255,.8)",s.beginPath(),s.roundRect(244,416,280,40,20),s.fill(),s.fillStyle="#a9c9e4";for(let o=0;o<6;o++)s.beginPath(),s.roundRect(262+o*42,424,28,24,8),s.fill();t=new cn(i),t.colorSpace=Te}ri=new en({map:t,toneMapped:!1,transparent:!0,opacity:0}),bp.color.set(te.dark===!1?3233654:9746901),ve=te.laptop===!1?cv():lv(),Qe.add(ve),yu=!0,jf(ve),Gf(ve,new Set([...Xs,...jo.map(i=>i.rotor),...je?[je]:[]])),ve.traverse(i=>{if(!i.isMesh)return;let s=Array.isArray(i.material)?i.material[0]:i.material;s?.transparent&&s.opacity<.6||(i.castShadow=!0,i.receiveShadow=!0)});let e=new dn().setFromObject(ve);Bi.fit(e.getCenter(new D),e.getBoundingSphere(new Bn).radius,e.min.y),An?Bi.finish():Bi.restart(),yp(te.dark===!0),ea=null,Rn=null,te.inspection&&Rp(),An=!!te.reducedMotion||matchMedia("(prefers-reduced-motion: reduce)").matches,Hn=!0,Ec=performance.now(),je&&(je.rotation.x=Math.PI/2),ye.update(),We()}function Ap(){if(!ve)return;let n=new dn().setFromObject(ve).getBoundingSphere(new Bn),t=Math.min(ke.degToRad(fe.fov),2*Math.atan(Math.tan(ke.degToRad(fe.fov)/2)*fe.aspect)),e=n.radius/Math.sin(t/2)*.94,i=new D(te.laptop===!1?-.48:.48,.34,.81).normalize();return{position:n.center.clone().addScaledVector(i,e),target:n.center.clone()}}function Rp(){let n=Ap();n&&(Rn=null,ye.target.copy(n.target),fe.position.copy(n.position),fe.lookAt(ye.target),Tu=n)}function Cp(n,t){if(An){fe.position.copy(n),ye.target.copy(t),fe.lookAt(t),Rn=null,We();return}Rn={to:n.clone(),target:t.clone(),velocity:Rn?Rn.velocity:new D,targetVelocity:Rn?Rn.targetVelocity:new D},We()}function Pp(){let n=Ap();n&&(Tu=n,Cp(n.position,n.target))}function hv(n){Cn=!1,Hn&&(je&&(je.rotation.x=-.19),ve.rotation.y=0,ri.opacity=1,Hn=!1),Qe.updateMatrixWorld(!0),ea=n.label;let t=Tu;if(!t)return;let e,i;if(!n.label)e=t.target.clone(),i=t.position.clone();else{let s=["\u663E\u793A\u5668","\u7CFB\u7EDF","\u70E4\u673A"].includes(n.label)?"\u663E\u793A\u5668\u4E2D\u5FC3":n.label==="\u58F0\u5361"&&te.laptop!==!1?"\u626C\u58F0\u5668":n.label;e=(bs[s]||bs.\u4E3B\u677F).getWorldPosition(new D),n.label==="\u70E4\u673A"&&e.lerp(bs.\u6563\u70ED.getWorldPosition(new D),te.laptop===!1?.5:.28);let o=["\u6444\u50CF\u5934","\u663E\u793A\u5668","\u7CFB\u7EDF","\u70E4\u673A"].includes(n.label),a=n.label==="\u952E\u76D8",l=n.label==="\u70E4\u673A"?te.laptop===!1?7.4:5.4:n.label==="\u6444\u50CF\u5934"?1.1:a?4:o?4.5:n.label==="\u4E3B\u677F"?3.5:2.8;l*=Math.max(1,.85/fe.aspect);let c=o?new D(.06,.12,1):a||te.laptop!==!1?new D(.12,1,.68):new D(-1,.32,.45);n.label==="\u6563\u70ED"&&te.laptop===!1&&c.set(.1,.2,1),i=e.clone().addScaledVector(c.normalize(),l)}Cp(i,e)}async function _p(){return xc||(xc=(async()=>{me=rp({renderer:ce,invalidate:We,offset:3.6,scale:.18,floor:!1,post:r=>window.chrome?.webview?.postMessage(r)}),Qe.add(me.scene),me.scene.visible=!1,me.setActive(!1),ce.shadowMap.enabled=!0,ce.shadowMap.type=ms,ce.shadowMap.autoUpdate=!1;let n=new Set;me.scene.traverse(r=>{r.isMesh&&r.material.map&&n.add(r.material.map)});for(let r of n)ce.initTexture(r);Mu=!0,me.scene.visible=!0;let t=new Map;try{await ce.compileAsync(Qe,fe),ve.traverse(r=>{for(let o of r.material?Array.isArray(r.material)?r.material:[r.material]:[])t.has(o)||(t.set(o,o.transparent),o.transparent||(o.transparent=!0,o.needsUpdate=!0))}),await ce.compileAsync(Qe,fe)}finally{for(let[r,o]of t)r.transparent!==o&&(r.transparent=o,r.needsUpdate=!0);Mu=!1,me.scene.visible=!1}let e=new ln(8,8),i=ce.getRenderTarget(),s=ve.visible;ve.visible=!1,me.scene.visible=!0;try{ce.setRenderTarget(e),ce.render(Qe,me.camera)}finally{ce.setRenderTarget(i),e.dispose(),ve.visible=s,me.scene.visible=!1,me.setLightWeight(0)}We()})(),xc)}function xp(n,t){si=n,ye.enabled=!n,me.setActive(n),me.scene.visible=!0,mi={from:Nn,to:n?1:0,start:performance.now()},gi={from:Gr,to:n?0:1,start:performance.now()+(n?150:0),duration:n?1250:850},Ip(t,Sp+250),n&&(me.receive({type:"theme",dark:te.dark}),window.chrome?.webview?.postMessage({type:"keyboardReady"})),We()}function Ip(n,t){Mp=performance.now()+t,Hr=Math.max(Hr,Math.ceil(Number(n)||innerWidth)),ce.setSize(Hr,vc,!1),Xr(),clearTimeout(Su),Su=setTimeout(Xr,t+50)}function Cu(n){if(n.type==="inspectionComplete"){if(!te.inspection||!ve)return;++Ko,si=!1,mi=null,Nn=0,gi=null,Sc(1),ve.visible=!0,ye.enabled=!0,me&&(me.setActive(!1),me.scene.visible=!1),Oi.setActive(!1),Ws=!!n.active,ea=null,Cn=!1,Ws?(Ys.start({dark:te.dark,reduced:An||matchMedia("(prefers-reduced-motion: reduce)").matches}),Pp()):Ys.stop(),We();return}if(n.type==="prepareKeyboard"){te.inspection&&_p().then(()=>{n.notify&&(Ip(n.width,900),window.chrome?.webview?.postMessage({type:"keyboardPrepared"}))}).catch(t=>window.chrome?.webview?.postMessage({type:"keyboardError",message:String(t)}));return}if(n.type==="keyboardMode"){if(!te.inspection||!ve)return;let t=++Ko;n.active?_p().then(()=>{t===Ko&&xp(!0,n.width)}).catch(e=>window.chrome?.webview?.postMessage({type:"keyboardError",message:String(e)})):me&&(si||Nn>0)&&xp(!1,n.width);return}if(n.type==="keyboard"){si&&me?.receive(n.message);return}if(n.type==="stress"){te.inspection&&ri&&(si||(gi=null,Sc(1),ve.visible=!0),Oi.setActive(!!n.active),We());return}if(n.type==="stressSample"){te.inspection&&Oi.setSample(n);return}if(n.type==="inspectionFocus"){te.inspection&&ve&&hv(n);return}if(n.type==="prepareFocus"||n.type==="focus"){if(te.inspection)return;(n.type==="prepareFocus"?Fn.prepare(n,Cn):Fn.start(n,Cn)).catch(e=>window.chrome?.webview?.postMessage({type:"focusFailed",requestId:n.requestId??0,message:e.message})),Cn=!1;return}if(n.type==="unfocus"){Fn.close(!!n.immediate,n.requestId);return}if(n.type==="pause"){Vr=n.value,Vr?(cancelAnimationFrame(Es),Es=0):We();return}if(n.type==="drag"){if(Fn.active){Fn.drag(n.dx,n.dy);return}let t=fe.position.clone().sub(ye.target),e=new ds().setFromVector3(t);e.theta-=n.dx*.008,e.phi=Math.max(.18,Math.min(Math.PI*.75,e.phi-n.dy*.008)),fe.position.copy(ye.target).add(new D().setFromSpherical(e)),ye.update(),We();return}if(n.type==="auto"){Cn=!!n.value,We();return}if(n.type==="replay"){Hn=!0,Ec=performance.now(),We();return}if(n.type==="layout"){te.connectors=n.connectors,te.starts=n.starts||te.starts,We();return}if(n.type==="snapshot"){Au(!0);return}if(n.type==="theme"){te.dark=n.dark,Ys.dark=!!n.dark,me?.receive(n),bp.color.set(n.dark?9746901:3233654),yp(!!n.dark),Bi.setTheme(!!n.dark),We();return}Ru(n).catch(t=>window.chrome?.webview?.postMessage({type:"error",message:t.message}))}addEventListener("visibilitychange",()=>{document.hidden?(cancelAnimationFrame(Es),Es=0):We()});window.hardwareSnapshot=()=>Au(!0);window.hardwareSceneState=()=>({opening:Hn,lidAngle:je?.rotation.x,anchors:wu(),camera:fe.position.toArray(),target:ye.target.toArray(),screen:{wallpaper:!!te.wallpaper,width:ri?.map?.image?.width,height:ri?.map?.image?.height},completion:Ys.state(),render:{frame:Es,calls:vp,pixelRatio:ce.getPixelRatio(),samples:qs.samples},inspection:te.inspection?{label:ea,moving:!!Rn,modelVisible:ve?.visible,modelOpacity:Gr,modelPosition:ve?.position.toArray(),modelScale:ve?.scale.toArray()}:null,keyboard:me?{active:si,sceneVisible:me.scene.visible,blend:Nn,moving:!!mi,...me.getState()}:null,stress:Oi.state(),surround:Bi.state(),autoRotate:Cn,paused:Vr,fanSpeed:Gs,fanTrailOpacity:Qo[0]?.opacity??0,fanAngles:Xs.map(n=>n.rotation.z),interiorFanAngles:Object.fromEntries(jo.map(({id:n,rotor:t})=>[n,t.rotation.z])),focus:Fn.state()});window.receiveHardware=Cu;ce.domElement.addEventListener("webglcontextlost",n=>{n.preventDefault(),window.chrome?.webview?.postMessage({type:"error",message:"WebGL context lost"})});addEventListener("pagehide",()=>{++Ko,clearTimeout(Su),me?.dispose(),Ys.dispose()});window.renderHardware=Ru;window.chrome?.webview?.addEventListener("message",n=>Cu(n.data));var qr=document.createElement("div");qr.className="toolbar";qr.innerHTML='<button id="rotate" aria-pressed="false">\u81EA\u52A8\u65CB\u8F6C</button><button id="replay">\u91CD\u64AD\u5F00\u673A</button>';document.body.append(qr);qr.querySelector("#rotate").onclick=n=>{Cn=!Cn,n.target.setAttribute("aria-pressed",String(Cn)),We()};qr.querySelector("#replay").onclick=()=>{Hn=!0,Ec=performance.now(),We()};window.chrome?.webview?.postMessage({type:"ready"});window.chrome?.webview||(document.body.style.background="#111820",Ru({laptop:new URLSearchParams(location.search).get("kind")!=="desktop",labels:["\u5904\u7406\u5668","\u5185\u5B58","\u786C\u76D8","\u663E\u793A\u5668","\u663E\u5361","\u7535\u6C60"],connectors:!1}));})();
/*! Bundled license information:

three/build/three.core.js:
three/build/three.module.js:
  (**
   * @license
   * Copyright 2010-2026 Three.js Authors
   * SPDX-License-Identifier: MIT
   *)
*/

import * as THREE from 'three';
import { createKeyboardScene } from './scene-controller.js';
import { createInk } from '../HardwareScene/outline.js';

const renderer=new THREE.WebGLRenderer({antialias:false,alpha:true});
renderer.setClearColor(0,0);renderer.setPixelRatio(Math.min(devicePixelRatio,1.5));
renderer.shadowMap.enabled=true;renderer.shadowMap.type=THREE.PCFShadowMap;
renderer.shadowMap.autoUpdate=false;
renderer.outputColorSpace=THREE.SRGBColorSpace;renderer.toneMapping=THREE.NoToneMapping;
renderer.domElement.setAttribute('aria-label','3D 键盘，按下实体键盘进行检测，点击键帽可预览镜头');
document.body.prepend(renderer.domElement);
// Cel shading needs no environment map; the ink pass draws the contour from the same render.
const world=new THREE.Scene();
const ink=createInk(renderer,{ink:0x2b3445,width:1.35,strength:.92});
let drawCalls=0,quality=2,qualityClock=0,qualitySlow=0,lastTick=0;
let frame=0,disposed=false;
function requestFrame(){if(!frame&&!disposed&&!document.hidden)frame=requestAnimationFrame(tick);}
function tick(now){
 frame=0;if(disposed||document.hidden)return;
 const elapsed=lastTick?(now-lastTick)/1000:1/60;lastTick=now;
 // Adaptive quality: drop multisampling and the extra pixel ratio when the frame rate cannot
 // be held, which is what a slow or software renderer looks like.
 if(quality>0&&elapsed<1){
  qualityClock+=elapsed;
  if(qualityClock>=1.2){qualitySlow=elapsed>.034?qualitySlow+1:0;qualityClock=0;
   if(qualitySlow>=2){quality=0;ink.setSamples(0);renderer.setPixelRatio(1);resize();}}
 }
 const moving=keyboard.update(now);drawCalls=ink.render(world,keyboard.camera).calls;if(moving)requestFrame();
}
const keyboard=createKeyboardScene({renderer,invalidate:requestFrame,post:message=>window.chrome?.webview?.postMessage(message)});
world.add(keyboard.scene);
function resize(){renderer.setSize(innerWidth,innerHeight);keyboard.resize(innerWidth,innerHeight);requestFrame();}
resize();
renderer.domElement.addEventListener('webglcontextlost',e=>{e.preventDefault();window.chrome?.webview?.postMessage({type:'error'});});
window.chrome?.webview?.addEventListener('message',e=>keyboard.receive(e.data));
addEventListener('resize',resize);
document.addEventListener('visibilitychange',()=>{keyboard.setActive(!document.hidden);if(document.hidden){cancelAnimationFrame(frame);frame=0;}else requestFrame();});
addEventListener('pagehide',()=>{disposed=true;cancelAnimationFrame(frame);keyboard.dispose();ink.dispose();renderer.dispose();});
document.getElementById('loading').remove();
window.keyboardTest={receive:keyboard.receive,getState:()=>({...keyboard.getState(),frame,drawCalls,samples:ink.samples})};
window.chrome?.webview?.postMessage({type:'ready'});

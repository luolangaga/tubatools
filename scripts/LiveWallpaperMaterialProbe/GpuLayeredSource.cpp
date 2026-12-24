#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <d3d11_1.h>
#include <dxgi1_2.h>
#include <dcomp.h>
#include <commctrl.h>
#include <wrl/client.h>
#include <string>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <algorithm>
using Microsoft::WRL::ComPtr;
static UINT W=320,H=220;static bool paused=false,replaceRequested=false;static unsigned pattern=0;
static HWND parent=nullptr,child=nullptr,iconFrame=nullptr,iconList=nullptr,cover=nullptr;static unsigned displayedFrame=0;
static void CreateOwnIconView(){
    if(iconList)return;
    INITCOMMONCONTROLSEX cc{sizeof(INITCOMMONCONTROLSEX),ICC_LISTVIEW_CLASSES};InitCommonControlsEx(&cc);
    WNDCLASSW c{};c.lpfnWndProc=DefWindowProcW;c.hInstance=GetModuleHandleW(nullptr);c.lpszClassName=L"SHELLDLL_DefView";RegisterClassW(&c);
    iconFrame=CreateWindowExW(WS_EX_NOACTIVATE,c.lpszClassName,L"Synthetic empty icon view",WS_CHILD|WS_VISIBLE,0,0,10,10,parent,nullptr,c.hInstance,nullptr);
    iconList=CreateWindowExW(WS_EX_NOACTIVATE,WC_LISTVIEWW,L"Synthetic empty list",WS_CHILD|WS_VISIBLE|LVS_ICON,0,0,10,10,iconFrame,nullptr,c.hInstance,nullptr);
}
static LRESULT CALLBACK WindowProc(HWND hwnd,UINT msg,WPARAM wp,LPARAM lp){
    if(msg==WM_APP+1&&hwnd==parent){paused=(wp!=0);return 0;}
    if(msg==WM_APP+2&&hwnd==parent){replaceRequested=true;return 0;}
    if(msg==WM_APP+3&&hwnd==parent){pattern=(unsigned)wp;return 0;}
    if(msg==WM_APP+5&&hwnd==parent)return displayedFrame;
    if(msg==WM_APP+6&&hwnd==parent){if(wp)CreateOwnIconView();else if(iconFrame){DestroyWindow(iconFrame);iconFrame=nullptr;iconList=nullptr;}return 0;}
    if(msg==WM_APP+7&&hwnd==parent&&iconList){NotifyWinEvent((DWORD)wp,iconList,OBJID_CLIENT,CHILDID_SELF);return 0;}
    if(msg==WM_APP+9&&hwnd==parent){ShowWindow(child,wp?SW_SHOWNA:SW_HIDE);return 0;}
    if(msg==WM_APP+8&&hwnd==parent){
        if(wp&&!cover){RECT r{};GetWindowRect(parent,&r);wchar_t cls[128]{};GetClassNameW(parent,cls,128);
            cover=CreateWindowExW(WS_EX_TOPMOST|WS_EX_NOACTIVATE|WS_EX_TOOLWINDOW,cls,L"Synthetic visible cover",WS_POPUP,r.left,r.top,r.right-r.left,r.bottom-r.top,nullptr,nullptr,GetModuleHandleW(nullptr),nullptr);
            SetWindowPos(cover,HWND_TOPMOST,r.left,r.top,r.right-r.left,r.bottom-r.top,SWP_NOACTIVATE|SWP_SHOWWINDOW);}
        else if(!wp&&cover){DestroyWindow(cover);cover=nullptr;}return 0;
    }
    if(msg==WM_DESTROY&&hwnd==parent){PostQuitMessage(0);return 0;}
    if(msg==WM_ERASEBKGND)return 1;
    if(msg==WM_PAINT){PAINTSTRUCT ps{};BeginPaint(hwnd,&ps);EndPaint(hwnd,&ps);return 0;}
    return DefWindowProcW(hwnd,msg,wp,lp);
}
static void Check(HRESULT hr,const char* where){if(FAILED(hr)){std::cerr<<where<<" 0x"<<std::hex<<(unsigned)hr<<"\n";throw hr;}}
int wmain(int argc,wchar_t**argv){
    if(argc!=4)return 2;
    const std::wstring token=argv[1];const std::filesystem::path meta=argv[2];const std::wstring mode=argv[3];const bool composition=mode==L"dcomp";const bool fullSize=mode==L"hwnd-large-full";const bool large=mode==L"hwnd-large"||fullSize;if(large){W=2880;H=1800;}
    if(token.size()!=32||token.find_first_not_of(L"0123456789abcdef")!=std::wstring::npos)return 3;
    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    const std::wstring cls=L"TubaGpuSource-"+token;
    WNDCLASSW wc{};wc.lpfnWndProc=WindowProc;wc.hInstance=GetModuleHandleW(nullptr);wc.lpszClassName=cls.c_str();RegisterClassW(&wc);
    const int x=fullSize?0:std::max(40,GetSystemMetrics(SM_CXSCREEN)-430),y=fullSize?0:std::max(80,GetSystemMetrics(SM_CYSCREEN)/3);const int parentW=fullSize?(int)W:(large?344:(int)W+24),parentH=fullSize?(int)H:(large?244:(int)H+24);
    parent=CreateWindowExW((fullSize?0:WS_EX_TOPMOST)|WS_EX_NOACTIVATE|WS_EX_TOOLWINDOW,cls.c_str(),L"Tuba synthetic hardware GPU source",WS_POPUP,x,y,parentW,parentH,nullptr,nullptr,wc.hInstance,nullptr);
    if(!parent){std::cerr<<"Create parent error="<<GetLastError()<<"\n";return 4;}
    child=CreateWindowExW(WS_EX_LAYERED|WS_EX_NOACTIVATE,cls.c_str(),L"Synthetic layered GPU child",WS_CHILD|WS_VISIBLE,fullSize?0:12,fullSize?0:12,W,H,parent,nullptr,wc.hInstance,nullptr);
    if(!child){std::cerr<<"Create layered child error="<<GetLastError()<<"\n";DestroyWindow(parent);return 5;}
    if(!SetLayeredWindowAttributes(child,0,255,LWA_ALPHA)){std::cerr<<"SetLayeredWindowAttributes error="<<GetLastError()<<"\n";DestroyWindow(parent);return 6;}
    SetWindowPos(parent,fullSize?HWND_BOTTOM:HWND_TOPMOST,x,y,parentW,parentH,SWP_NOACTIVATE|SWP_SHOWWINDOW);
    try{
        ComPtr<ID3D11Device> device;ComPtr<ID3D11DeviceContext> context;
        D3D_FEATURE_LEVEL feature{};Check(D3D11CreateDevice(nullptr,D3D_DRIVER_TYPE_HARDWARE,nullptr,D3D11_CREATE_DEVICE_BGRA_SUPPORT,nullptr,0,D3D11_SDK_VERSION,&device,&feature,&context),"hardware D3D11CreateDevice");
        ComPtr<ID3D11DeviceContext1> ctx1;Check(context.As(&ctx1),"ID3D11DeviceContext1");
        ComPtr<IDXGIDevice> dxgi;Check(device.As(&dxgi),"IDXGIDevice");
        ComPtr<IDXGIAdapter> adapter;Check(dxgi->GetAdapter(&adapter),"adapter");
        ComPtr<IDXGIFactory2> factory;Check(adapter->GetParent(IID_PPV_ARGS(&factory)),"factory2");
        DXGI_SWAP_CHAIN_DESC1 sd{};sd.Width=W;sd.Height=H;sd.Format=DXGI_FORMAT_B8G8R8A8_UNORM;sd.SampleDesc.Count=1;sd.BufferUsage=DXGI_USAGE_RENDER_TARGET_OUTPUT;sd.BufferCount=2;sd.Scaling=DXGI_SCALING_STRETCH;sd.SwapEffect=DXGI_SWAP_EFFECT_FLIP_SEQUENTIAL;sd.AlphaMode=composition?DXGI_ALPHA_MODE_PREMULTIPLIED:DXGI_ALPHA_MODE_IGNORE;
        ComPtr<IDXGISwapChain1> swap;ComPtr<IDCompositionDevice> dc;ComPtr<IDCompositionTarget> dcTarget;ComPtr<IDCompositionVisual> dcVisual;ComPtr<ID3D11Texture2D> back;ComPtr<ID3D11RenderTargetView> view;
        auto setupSwap=[&](){
        if(composition){
            Check(factory->CreateSwapChainForComposition(device.Get(),&sd,nullptr,&swap),"composition swapchain");
            Check(DCompositionCreateDevice(dxgi.Get(),IID_PPV_ARGS(&dc)),"source DComp device");
            Check(dc->CreateTargetForHwnd(child,TRUE,&dcTarget),"source child DComp target");
            Check(dc->CreateVisual(&dcVisual),"source visual");Check(dcVisual->SetContent(swap.Get()),"source content swapchain");Check(dcTarget->SetRoot(dcVisual.Get()),"source root");Check(dc->Commit(),"source commit");
        }else Check(factory->CreateSwapChainForHwnd(device.Get(),child,&sd,nullptr,nullptr,&swap),"child HWND swapchain");
        Check(swap->GetBuffer(0,IID_PPV_ARGS(&back)),"backbuffer");Check(device->CreateRenderTargetView(back.Get(),nullptr,&view),"RTV");
        };setupSwap();
        auto WriteIdentity=[&](){std::filesystem::path temp=meta;temp+=L".tmp";{std::ofstream out(temp);out<<GetCurrentProcessId()<<" "<<(unsigned long long)(uintptr_t)parent<<" "<<(unsigned long long)(uintptr_t)child<<" "<<W<<" "<<H<<" "<<(large?"hwnd-large":(composition?"dcomp":"hwnd"))<<"\n";}MoveFileExW(temp.c_str(),meta.c_str(),MOVEFILE_REPLACE_EXISTING|MOVEFILE_WRITE_THROUGH);};WriteIdentity();
        unsigned frame=0;MSG msg{};
        const float dark[4]={.07f,.085f,.10f,1},white[4]={.92f,.91f,.88f,1};
        while(true){
            while(PeekMessageW(&msg,nullptr,0,0,PM_REMOVE)){if(msg.message==WM_QUIT)return 0;TranslateMessage(&msg);DispatchMessageW(&msg);}
            if(replaceRequested){
                replaceRequested=false;context->ClearState();context->Flush();if(dcTarget){dcTarget->SetRoot(nullptr);dc->Commit();}
                view.Reset();back.Reset();dcVisual.Reset();dcTarget.Reset();dc.Reset();swap.Reset();
                HWND old=child;DestroyWindow(old);
                child=CreateWindowExW(WS_EX_LAYERED|WS_EX_NOACTIVATE,cls.c_str(),L"Replacement synthetic GPU child",WS_CHILD|WS_VISIBLE,fullSize?0:12,fullSize?0:12,W,H,parent,nullptr,wc.hInstance,nullptr);
                if(!child||!SetLayeredWindowAttributes(child,0,255,LWA_ALPHA))throw E_FAIL;
                SetWindowPos(child,HWND_BOTTOM,fullSize?0:12,fullSize?0:12,W,H,SWP_NOACTIVATE|SWP_SHOWWINDOW);
                setupSwap();WriteIdentity();frame=0;
            }
            if(paused){Sleep(6);continue;}
            if(pattern==1||pattern==2||pattern==4){
                const float grayDark[4]={.08f,.08f,.08f,1},grayLight[4]={.90f,.90f,.90f,1};
                const float solid[4]={.23f,.23f,.23f,1};
                context->ClearRenderTargetView(view.Get(),pattern==4?solid:pattern==1?grayDark:dark);
                if(pattern==4){}else if(pattern==1){
                    for(int x=0;x<345;x+=17){D3D11_RECT stripe{x,0,x+8,245};ctx1->ClearView(view.Get(),grayLight,&stripe,1);}
                    const float mid[4]={.48f,.48f,.48f,1};
                    for(int y=0;y<245;y+=21){D3D11_RECT line{0,y,345,y+2};ctx1->ClearView(view.Get(),mid,&line,1);}
                }else{
                    // Paint a smooth, natural palette of dark sky, warm skin,
                    // earthy yellow, deep foliage and cool blue, plus fine
                    // high-contrast structure across the rim. Entirely synthetic.
                    const float colors[6][3]={{.07f,.10f,.15f},{.79f,.52f,.42f},{.91f,.74f,.62f},{.38f,.43f,.24f},{.12f,.27f,.24f},{.18f,.30f,.46f}};
                    for(int x=0;x<345;x+=3){
                        float u=x/344.f*5,blend=u-(int)u;int i=std::min(4,(int)u);
                        float pixel[4]={colors[i][0]*(1-blend)+colors[i+1][0]*blend,colors[i][1]*(1-blend)+colors[i+1][1]*blend,colors[i][2]*(1-blend)+colors[i+1][2]*blend,1};
                        D3D11_RECT col{x,0,std::min(345,x+3),245};ctx1->ClearView(view.Get(),pixel,&col,1);
                    }
                    const float warm[4]={.91f,.72f,.60f,1},deep[4]={.07f,.09f,.14f,1};
                    for(int y=12;y<245;y+=37){D3D11_RECT line{0,y,345,y+4};ctx1->ClearView(view.Get(),(y/37)%2?warm:deep,&line,1);}
                    D3D11_RECT patch{145,52,171,206};ctx1->ClearView(view.Get(),warm,&patch,1);
                }
                HRESULT hr=swap->Present(1,0);if(FAILED(hr))Check(hr,"palette Present");if(hr==DXGI_STATUS_OCCLUDED)Sleep(12);frame++;displayedFrame++;continue;
            }
            context->ClearRenderTargetView(view.Get(),dark);
            const int phase=(int)((frame*(pattern==3?9:1))%20);const float gold[4]={1,.65f,.12f,1};
            for(int xx=-40+phase;xx<(int)W;xx+=40){
                D3D11_RECT stripe{std::max(0,xx),0,std::min((int)W,xx+19),(LONG)H};if(stripe.right>stripe.left)ctx1->ClearView(view.Get(),white,&stripe,1);
                D3D11_RECT line{std::max(0,xx+19),0,std::min((int)W,xx+22),(LONG)H};if(line.right>line.left)ctx1->ClearView(view.Get(),gold,&line,1);
            }
                        // Distinguish the large ROI from the top-left: an actual GPU-rendered
            // y-dependent band in the 1200,700 region. Moving stripes still cross it.
            if(large){const float blue[4]={.13f,.27f,.82f,1};D3D11_RECT band{0,700,(LONG)W,740};ctx1->ClearView(view.Get(),blue,&band,1);const float pink[4]={.94f,.24f,.56f,1};D3D11_RECT patch{1238+(int)(frame%23),746,1292+(int)(frame%23),784};ctx1->ClearView(view.Get(),pink,&patch,1);}
            // Small moving green/cyan marker verifies fresh frames and exact child mapping.
            const float teal[4]={.12f,.78f,.62f,1};int pos=10+(int)(frame%120);
            D3D11_RECT marker{pos,35,pos+14,58};ctx1->ClearView(view.Get(),teal,&marker,1);
            // Self-generated test marker, only latency pattern. Two 8x8 RGB blocks
            // encode modulo-2^24 monotonic milliseconds and monotonic frame ID.
            if(pattern==3){
                auto stamp=[&](unsigned v,int x){float c[4]={(v&255)/255.f,((v>>8)&255)/255.f,((v>>16)&255)/255.f,1};D3D11_RECT block{x,0,x+8,8};ctx1->ClearView(view.Get(),c,&block,1);};
                stamp((unsigned)GetTickCount64(),0);stamp(displayedFrame,8);
            }
            HRESULT hr=swap->Present(1,0);if(FAILED(hr))Check(hr,"Present");if(hr==DXGI_STATUS_OCCLUDED)Sleep(12);
            if(frame==4){
                ComPtr<IDCompositionDevice> test;ComPtr<IUnknown> wrapper;HRESULT a=DCompositionCreateDevice(dxgi.Get(),IID_PPV_ARGS(&test));
                HRESULT b=SUCCEEDED(a)?test->CreateSurfaceFromHwnd(child,&wrapper):a;
                std::cerr<<"same-process legacy CreateSurfaceFromHwnd HRESULT=0x"<<std::hex<<(unsigned)b<<"\n";
                if(SUCCEEDED(b)){ComPtr<IDXGISurface> surf;ComPtr<ID3D11Texture2D> texture;ComPtr<IDCompositionSurface> cs;std::cerr<<"same-process wrapper QI DXGI 0x"<<(unsigned)wrapper.As(&surf)<<" texture 0x"<<(unsigned)wrapper.As(&texture)<<" compositionSurface 0x"<<(unsigned)wrapper.As(&cs)<<"\n";}
                ComPtr<IDCompositionDesktopDevice> modern;wrapper.Reset();a=DCompositionCreateDevice2(dxgi.Get(),IID_PPV_ARGS(&modern));b=SUCCEEDED(a)?modern->CreateSurfaceFromHwnd(child,&wrapper):a;
                std::cerr<<"same-process modern CreateSurfaceFromHwnd HRESULT=0x"<<(unsigned)b<<"\n";
            }
            frame++;displayedFrame++;
        }
    }catch(...){if(parent&&IsWindow(parent))DestroyWindow(parent);return 10;}
}

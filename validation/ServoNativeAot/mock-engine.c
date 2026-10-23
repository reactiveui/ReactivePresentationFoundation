/* Deterministic ABI test double. This is not Servo and never renders HTML. */
typedef unsigned long long uint64_t; typedef long long intptr_t;
typedef unsigned long long size_t;
#define NULL ((void*)0)
__declspec(dllimport) void* __cdecl malloc(size_t); __declspec(dllimport) void* __cdecl calloc(size_t,size_t); __declspec(dllimport) void __cdecl free(void*);
__declspec(dllimport) size_t __cdecl strlen(const char*); __declspec(dllimport) char* __cdecl strcpy(char*,const char*); __declspec(dllimport) char* __cdecl strncpy(char*,const char*,size_t); __declspec(dllimport) int __cdecl strncmp(const char*,const char*,size_t); __declspec(dllimport) void* __cdecl memcpy(void*,const void*,size_t); __declspec(dllimport) void* __cdecl memset(void*,int,size_t);
#define API __declspec(dllexport)
typedef struct { void* data; void (*load)(void*, int, void*); void (*frame)(void*, void*); } Delegate;
typedef struct View { Delegate delegate; unsigned width, height; int ready; char url[4096]; struct View* next; } View;
static View* views;
static unsigned runtimes;
static unsigned freed_views, freed_runtimes, free_view_thread, free_runtime_thread;
static int dialog_pending;
static unsigned free_callbacks_enabled, free_callback_attempts;
static Delegate last_delegate;
static void* last_view;
static uint64_t delayed_script_token;
static void (*delayed_script_callback)(uint64_t,int,unsigned,unsigned,double,const unsigned char*,size_t);
static void invoke_free_callbacks(Delegate d,void* view) { if(!free_callbacks_enabled)return;if(d.load){++free_callback_attempts;d.load(view,2,d.data);}if(d.frame){++free_callback_attempts;d.frame(view,d.data);} }
__declspec(dllimport) unsigned long __stdcall GetCurrentThreadId(void);
__declspec(dllimport) void* __stdcall CreateThread(void*,size_t,unsigned long (__stdcall *)(void*),void*,unsigned long,unsigned long*);
__declspec(dllimport) unsigned long __stdcall WaitForSingleObject(void*,unsigned long);
__declspec(dllimport) int __stdcall CloseHandle(void*);
API void* servo_builder_create(void) { return malloc(1); }
API void servo_builder_free(void* p) { free(p); }
API void* servo_builder_build(void* p) { free(p); ++runtimes; return malloc(1); }
API void servo_free(void* p) { ++freed_runtimes;free_runtime_thread=GetCurrentThreadId();invoke_free_callbacks(last_delegate,last_view);free(p); }
API void servo_setup_logging(void* p) { (void)p; }
API void* servo_rendering_context_create_software(unsigned w, unsigned h) { View* v=calloc(1,sizeof(View)); v->width=w; v->height=h; strcpy(v->url,"about:blank"); return v; }
API void servo_rendering_context_free(void* p) { free(p); }
API void* servo_webview_builder_create(void* runtime,void* context) { (void)runtime; return context; }
API void servo_webview_builder_set_delegate(View* v,Delegate d) { v->delegate=d; }
API void* servo_webview_builder_build(View* v) { v->next=views; views=v; return v; }
API void servo_webview_builder_free(void* p) { free(p); }
API void servo_webview_free(View* v) { ++freed_views;free_view_thread=GetCurrentThreadId();last_delegate=v->delegate;last_view=v;invoke_free_callbacks(v->delegate,v);View** p=&views; while(*p && *p!=v) p=&(*p)->next; if(*p) *p=v->next; free(v); }
API void servo_spin_event_loop(void* runtime) { (void)runtime; for(View* v=views;v;v=v->next) if(!v->ready) { v->ready=1; v->delegate.load(v,2,v->delegate.data); v->delegate.frame(v,v->delegate.data); } }
API int servo_webview_load(View* v,const char* url) { if(!strncmp(url,"reject:",7)) return -1; strncpy(v->url,url,sizeof(v->url)-1); v->delegate.load(v,0,v->delegate.data); v->delegate.load(v,2,v->delegate.data); v->delegate.frame(v,v->delegate.data); return 0; }
API void servo_webview_paint(View* v) { (void)v; }
API int rpf_servo_engine_capture_live(View* v,void (*callback)(const unsigned char*,unsigned,unsigned,int,void*),void* data) { size_t length=(size_t)v->width*v->height*4; unsigned char* pixels=malloc(length); for(size_t i=0;i<length;i++) pixels[i]=(unsigned char)(i%251); callback(pixels,v->width,v->height,0,data); memset(pixels,0,length); free(pixels); return 0; }
API int rpf_servo_engine_resize(View* v,unsigned w,unsigned h,float scale) { (void)scale; v->width=w;v->height=h;return 0; }
API int rpf_servo_engine_history_flags(View* v) { (void)v;return 3; }
API int rpf_servo_engine_traverse(View* v,int direction) { (void)v;(void)direction;return 0; }
API int rpf_servo_engine_reload(View* v) { v->delegate.frame(v,v->delegate.data);return 0; }
API intptr_t rpf_servo_engine_current_url(View* v,unsigned char* bytes,size_t capacity) { size_t n=strlen(v->url);if(bytes && capacity>=n)memcpy(bytes,v->url,n);return (intptr_t)n; }
API int rpf_servo_engine_focus(View* v,unsigned focused) { (void)v;return focused<=1?0:-1; }
API int rpf_servo_engine_pointer(View* v,unsigned action,int button,double x,double y) { (void)v;(void)action;(void)button;(void)x;(void)y;return 0; }
API int rpf_servo_engine_wheel(View* v,double x,double y,double dx,double dy,unsigned mode) { (void)v;(void)x;(void)y;(void)dx;(void)dy;return mode<=2?0:-1; }
API int rpf_servo_engine_clear_text(View* v) { (void)v;return 0; }
API int rpf_servo_engine_external_keyboard(View* v,const void* packet,uint64_t stroke) { (void)v;(void)stroke;return packet?0:-1; }
API int rpf_servo_engine_commit_text(View* v,uint64_t stroke,const unsigned char* text,size_t length) { (void)v;(void)stroke;(void)text;(void)length;return 0; }
API int rpf_servo_engine_dialog_enable(uint64_t token,unsigned enabled) { (void)token;if(enabled>1)return -1;dialog_pending=enabled;return 0; }
API int rpf_servo_engine_dialog_next(uint64_t token,uint64_t* request,unsigned char* buffer,size_t capacity,size_t* required) { (void)token;if(!request||!required)return -1;*request=0;*required=0;if(!dialog_pending)return 0;const char* packet="{\"kind\":3,\"message\":\"Fixture\",\"defaultValue\":\"42\"}";*request=9;*required=strlen(packet);if(capacity<*required)return -7;if(!buffer)return -1;memcpy(buffer,packet,*required);return 1; }
API int rpf_servo_engine_dialog_respond(uint64_t token,uint64_t request,unsigned accepted,const unsigned char* text,size_t length) { (void)token;(void)accepted;(void)text;(void)length;if(!dialog_pending||request!=9)return -1;dialog_pending=0;return 0; }
API int rpf_servo_engine_load_headers(View* v,const unsigned char* url,size_t length,const unsigned char* headers,size_t headers_length) { (void)headers;(void)headers_length;if(length>=sizeof(v->url))return -1;memcpy(v->url,url,length);v->url[length]=0;v->delegate.load(v,2,v->delegate.data);return 0; }
API int rpf_servo_engine_load_request(View* v,const unsigned char* url,size_t length,const unsigned char* headers,size_t headers_length,const unsigned char* body,size_t body_length) { (void)body;(void)body_length;return rpf_servo_engine_load_headers(v,url,length,headers,headers_length); }
API int rpf_servo_engine_navigation_enable(uint64_t token) { (void)token;return 0; }
API int rpf_servo_engine_navigation_next(uint64_t token,unsigned* kind,uint64_t* request,unsigned char* buffer,size_t capacity,size_t* required) { (void)token;(void)buffer;(void)capacity;if(!kind||!request||!required)return -1;*kind=0;*request=0;*required=0;return 0; }
API int rpf_servo_engine_navigation_respond(uint64_t token,uint64_t request,unsigned allowed) { (void)token;(void)request;(void)allowed;return -1; }
API int rpf_servo_engine_evaluate(View* v,const unsigned char* script,size_t length,uint64_t token,void (*callback)(uint64_t,int,unsigned,unsigned,double,const unsigned char*,size_t)) { (void)v;if(length && script[0]=='d'){delayed_script_token=token;delayed_script_callback=callback;return 0;}if(length && script[0]=='b'){const unsigned char invalid[]={255};callback(token,0,4,0,0,invalid,1);return 0;}callback(token,0,3,0,42,NULL,0);return length && script[0]=='e'?-8:0; }
API void mock_complete_delayed_script(void) { if(delayed_script_callback){void (*callback)(uint64_t,int,unsigned,unsigned,double,const unsigned char*,size_t)=delayed_script_callback;delayed_script_callback=NULL;callback(delayed_script_token,0,3,0,42,NULL,0);} }
#ifdef POPUP_FIXTURE
static unsigned popup_pending;
API int rpf_servo_engine_popup_enable(uint64_t parent,unsigned enabled) { (void)parent;popup_pending=enabled;return 0; }
API int rpf_servo_engine_popup_pending(uint64_t parent) { (void)parent;return (int)popup_pending; }
API int rpf_servo_engine_is_closed(uint64_t token) { (void)token;return 0; }
API int rpf_servo_engine_popup_take(uint64_t parent,uint64_t child,unsigned w,unsigned h,Delegate delegate,void** output) { (void)parent;(void)child;if(!popup_pending){*output=NULL;return 0;}popup_pending=0;View* v=servo_rendering_context_create_software(w,h);v->delegate=delegate;strcpy(v->url,"https://popup.test/adopted");v->ready=1;servo_webview_builder_build(v);*output=v;delegate.load(v,2,delegate.data);delegate.frame(v,delegate.data);return 1; }
#endif
API unsigned mock_runtime_count(void) { return runtimes; }
API unsigned mock_free_view_count(void) { return freed_views; }
API unsigned mock_free_runtime_count(void) { return freed_runtimes; }
API unsigned mock_free_view_thread(void) { return free_view_thread; }
API unsigned mock_free_runtime_thread(void) { return free_runtime_thread; }
API unsigned mock_current_thread(void) { return GetCurrentThreadId(); }
API void mock_enable_free_callbacks(void) { free_callbacks_enabled=1; }
API unsigned mock_free_callback_attempts(void) { return free_callback_attempts; }
API int mock_run_thread(unsigned long (__stdcall *callback)(void*),void* data) { void* thread=CreateThread(NULL,0,callback,data,0,NULL);if(!thread)return -1;unsigned long status=WaitForSingleObject(thread,10000);CloseHandle(thread);return status==0?0:-2; }
typedef struct { int (__cdecl *open)(const unsigned char*,size_t,unsigned,unsigned,uint64_t*); const unsigned char* path; size_t length; int status; unsigned owner; } AdapterThread;
static unsigned long __stdcall open_adapter_thread(void* data) { AdapterThread* state=data; uint64_t handle=0;state->owner=GetCurrentThreadId();state->status=state->open(state->path,state->length,1,1,&handle);return 0; }
API int mock_run_adapter_thread(void* open,const unsigned char* path,size_t length,int* status,unsigned* owner) { AdapterThread state={(int (__cdecl *)(const unsigned char*,size_t,unsigned,unsigned,uint64_t*))open,path,length,0,0};int result=mock_run_thread(open_adapter_thread,&state);*status=state.status;*owner=state.owner;return result; }

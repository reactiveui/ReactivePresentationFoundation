/* Native-only owner-thread cleanup. Never enter the AOT runtime from TLS destruction. */
#ifdef _WIN32
/* These stable Win32 declarations keep the shim usable with a linker-only MSVC
   installation and the repository's independently provisioned Windows SDK. */
typedef unsigned int uint32_t;
typedef unsigned __int64 uint64_t;
typedef unsigned __int64 uintptr_t;
typedef struct { void *value; } SRWLOCK;
typedef struct { void *value; } INIT_ONCE;
typedef INIT_ONCE *PINIT_ONCE;
typedef void *PVOID;
typedef unsigned long DWORD;
typedef int BOOL;
#define NULL ((void *)0)
#define TRUE 1
#define CALLBACK __stdcall
#define SRWLOCK_INIT {0}
#define INIT_ONCE_STATIC_INIT {0}
#define FLS_OUT_OF_INDEXES ((DWORD)0xffffffff)
__declspec(dllimport) void __stdcall AcquireSRWLockExclusive(SRWLOCK *);
__declspec(dllimport) void __stdcall ReleaseSRWLockExclusive(SRWLOCK *);
__declspec(dllimport) void __stdcall Sleep(DWORD);
__declspec(dllimport) DWORD __stdcall FlsAlloc(void (__stdcall *)(void *));
__declspec(dllimport) void *__stdcall FlsGetValue(DWORD);
__declspec(dllimport) BOOL __stdcall FlsSetValue(DWORD, void *);
__declspec(dllimport) BOOL __stdcall InitOnceExecuteOnce(PINIT_ONCE, BOOL (__stdcall *)(PINIT_ONCE, PVOID, PVOID *), PVOID, PVOID *);
void *__cdecl calloc(uintptr_t, uintptr_t);
void __cdecl free(void *);
static SRWLOCK gate = SRWLOCK_INIT;
#define LOCK() AcquireSRWLockExclusive(&gate)
#define UNLOCK() ReleaseSRWLockExclusive(&gate)
#define YIELD() Sleep(0)
#else
#include <stdint.h>
#include <stdlib.h>
#include <pthread.h>
#include <sched.h>
static pthread_mutex_t gate = PTHREAD_MUTEX_INITIALIZER;
#define LOCK() pthread_mutex_lock(&gate)
#define UNLOCK() pthread_mutex_unlock(&gate)
#define YIELD() sched_yield()
#endif

typedef void (*release_fn)(void *);
typedef struct owner { int closing; unsigned active; } owner;
typedef struct entry { struct entry *next; owner *thread; uint64_t id; int kind; void *resource; release_fn release; } entry;
static entry *entries;
static uint64_t retirement_generation;
static void *callbacks[4];
#ifdef _WIN32
static DWORD slot = FLS_OUT_OF_INDEXES;
static INIT_ONCE once = INIT_ONCE_STATIC_INIT;
#else
static pthread_key_t slot;
static pthread_once_t once = PTHREAD_ONCE_INIT;
static int slot_error;
#endif
static void cleanup_core(void *value) {
    owner *o = (owner *)value;
    entry *retired = NULL, **p, *e;
    if (!o) return;
    LOCK(); o->closing = 1;
    while (o->active) { UNLOCK(); YIELD(); LOCK(); }
    p = &entries;
    while ((e = *p) != NULL) {
        if (e->thread == o) { *p = e->next; e->next = retired; retired = e; }
        else p = &e->next;
    }
    ++retirement_generation;
    UNLOCK();
    /* Views always precede their runtimes, irrespective of registration order. */
    for (e = retired; e; e = e->next) if (e->kind == 1 && e->resource) e->release(e->resource);
    for (e = retired; e; e = e->next) if (e->kind == 2 && e->resource) e->release(e->resource);
    while (retired) { e = retired; retired = e->next; free(e); }
    free(o);
}
#ifdef _WIN32
static void CALLBACK cleanup(void *value) { cleanup_core(value); }
static BOOL CALLBACK initialize(PINIT_ONCE a, PVOID b, PVOID *c) { (void)a; (void)b; (void)c; slot = FlsAlloc(cleanup); return TRUE; }
static owner *current(void) {
    owner *o;
    InitOnceExecuteOnce(&once, initialize, NULL, NULL);
    if (slot == FLS_OUT_OF_INDEXES) return NULL;
    o = (owner *)FlsGetValue(slot);
    if (!o) { o = (owner *)calloc(1, sizeof(*o)); if (o && !FlsSetValue(slot, o)) { free(o); o = NULL; } }
    return o;
}
#else
static void initialize(void) { slot_error = pthread_key_create(&slot, cleanup_core); }
static owner *current(void) {
    owner *o;
    pthread_once(&once, initialize);
    if (slot_error) return NULL;
    o = (owner *)pthread_getspecific(slot);
    if (!o) { o = (owner *)calloc(1, sizeof(*o)); if (o && pthread_setspecific(slot, o)) { free(o); o = NULL; } }
    return o;
}
#endif
int rpf_lifetime_add(uint64_t id, int kind, void *resource, release_fn release) {
    owner *o = current(); entry *e;
    if (!o) return 0;
    e = (entry *)calloc(1, sizeof(*e)); if (!e) return 0;
    e->id=id; e->kind=kind; e->resource=resource; e->release=release; e->thread=o;
    LOCK(); e->next=entries; entries=e; UNLOCK(); return 1;
}
void rpf_lifetime_update(uint64_t id, int kind, void *resource) {
    entry *e; LOCK(); for(e=entries;e;e=e->next) if(e->id==id && e->kind==kind) { e->resource=resource; break; } UNLOCK();
}
void rpf_lifetime_remove(uint64_t id, int kind) {
    entry **p, *e; LOCK(); p=&entries;
    while((e=*p)!=NULL) { if(e->id==id && e->kind==kind) { *p=e->next; free(e); break; } p=&e->next; } UNLOCK();
}
int rpf_lifetime_alive(uint64_t id, int kind) {
    entry *e; int found=0; LOCK(); for(e=entries;e;e=e->next) if(e->id==id && e->kind==kind) { found=!e->thread->closing; break; } UNLOCK(); return found;
}
static owner *enter(uint64_t id, int kind) {
    entry *e; owner *o=NULL;
    LOCK(); for(e=entries;e;e=e->next) if(e->id==id && e->kind==kind && !e->thread->closing) { o=e->thread; ++o->active; break; } UNLOCK(); return o;
}
static void leave(owner *o) { LOCK(); --o->active; UNLOCK(); }
static void load(void *v, int s, void *d) { owner *o=enter((uint64_t)(uintptr_t)d,1); if(o) { ((void(*)(void*,int,void*))callbacks[0])(v,s,d); leave(o); } }
static void frame(void *v, void *d) { owner *o=enter((uint64_t)(uintptr_t)d,1); if(o) { ((void(*)(void*,void*))callbacks[1])(v,d); leave(o); } }
static void capture(unsigned char *p, uint32_t w,uint32_t h,int s,void*d) { owner *o=enter((uint64_t)(uintptr_t)d,1); if(o) { ((void(*)(unsigned char*,uint32_t,uint32_t,int,void*))callbacks[2])(p,w,h,s,d); leave(o); } }
static void script(uint64_t id,int s,uint32_t k,uint32_t b,double n,unsigned char*p,uintptr_t z) { owner *o=enter(id,3); if(o) { ((void(*)(uint64_t,int,uint32_t,uint32_t,double,unsigned char*,uintptr_t))callbacks[3])(id,s,k,b,n,p,z); leave(o); } }
void *rpf_lifetime_callback(int index, void *callback) {
    void *result=NULL;
    LOCK(); callbacks[index]=callback; UNLOCK();
    switch(index) { case 0: result=(void*)load; break; case 1: result=(void*)frame; break; case 2: result=(void*)capture; break; case 3: result=(void*)script; break; }
    return result;
}

uint64_t rpf_lifetime_generation(void) { uint64_t value; LOCK(); value=retirement_generation; UNLOCK(); return value; }

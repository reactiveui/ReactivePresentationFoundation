// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#include <stdio.h>
#include <stdlib.h>
#include <dlfcn.h>
#include <time.h>
#include "hostfxr.h"
#include "coreclr_delegates.h"

typedef int (*probe_fn)(void);
typedef char *(*failure_fn)(void);

int main(int argc, char **argv)
{
    if (argc != 5) {
        fprintf(stderr, "Usage: %s HOSTFXR RUNTIMECONFIG ASSEMBLY METHOD\n", argv[0]);
        return 2;
    }

    void *library = dlopen(argv[1], RTLD_LAZY | RTLD_LOCAL);
    if (library == NULL) {
        fprintf(stderr, "Could not load hostfxr: %s\n", dlerror());
        return 2;
    }

    hostfxr_initialize_for_runtime_config_fn initialize = (hostfxr_initialize_for_runtime_config_fn)dlsym(library, "hostfxr_initialize_for_runtime_config");
    hostfxr_get_runtime_delegate_fn get_delegate = (hostfxr_get_runtime_delegate_fn)dlsym(library, "hostfxr_get_runtime_delegate");
    hostfxr_close_fn close_host = (hostfxr_close_fn)dlsym(library, "hostfxr_close");
    if (initialize == NULL || get_delegate == NULL || close_host == NULL) {
        fprintf(stderr, "Required hostfxr entry point was not found.\n");
        return 2;
    }

    hostfxr_handle context = NULL;
    int status = initialize(argv[2], NULL, &context);
    if (status < 0 || context == NULL) {
        fprintf(stderr, "Runtime initialization failed: 0x%x\n", (unsigned int)status);
        return 2;
    }

    load_assembly_and_get_function_pointer_fn load = NULL;
    status = get_delegate(context, hdt_load_assembly_and_get_function_pointer, (void **)&load);
    close_host(context);
    if (status < 0 || load == NULL) {
        fprintf(stderr, "Runtime delegate failed: 0x%x\n", (unsigned int)status);
        return 2;
    }

    probe_fn probe = NULL;
    status = load(argv[3], "RPF.Wpf.Skia.Tests.NativeHostResourceAssemblyProbe, RPF.Wpf.Skia.Tests", argv[4], UNMANAGEDCALLERSONLY_METHOD, NULL, (void **)&probe);
    if (status < 0 || probe == NULL) {
        fprintf(stderr, "Managed probe could not be loaded: 0x%x\n", (unsigned int)status);
        return 2;
    }

    probe_fn poll = NULL;
    failure_fn failure = NULL;
    status = load(argv[3], "RPF.Wpf.Skia.Tests.NativeHostResourceAssemblyProbe, RPF.Wpf.Skia.Tests", "Poll", UNMANAGEDCALLERSONLY_METHOD, NULL, (void **)&poll);
    if (status < 0 || poll == NULL) {
        fprintf(stderr, "Managed poll could not be loaded: 0x%x\n", (unsigned int)status);
        return 2;
    }

    status = load(argv[3], "RPF.Wpf.Skia.Tests.NativeHostResourceAssemblyProbe, RPF.Wpf.Skia.Tests", "Failure", UNMANAGEDCALLERSONLY_METHOD, NULL, (void **)&failure);
    if (status < 0 || failure == NULL || probe() != 0) {
        fprintf(stderr, "Managed verification could not be started: 0x%x\n", (unsigned int)status);
        return 2;
    }

    const struct timespec delay = { 0, 100000000 };
    for (int attempt = 0; attempt < 300; attempt++) {
        int result = poll();
        if (result == 0) {
            return 0;
        }
        if (result < 0) {
            char *message = failure();
            fprintf(stderr, "Managed verification failed: %s\n", message == NULL ? "unknown failure" : message);
            free(message);
            return 1;
        }
        nanosleep(&delay, NULL);
    }

    fprintf(stderr, "Managed verification timed out.\n");
    return 2;
}

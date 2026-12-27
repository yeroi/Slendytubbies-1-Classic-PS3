#include <sys/prx.h>
#include <sys/memory.h>
#include <np.h>

SYS_MODULE_INFO(SL1Profile, 0, 1, 0);
SYS_MODULE_START(OnModuleStart);
SYS_MODULE_STOP(OnModuleStop);
SYS_LIB_DECLARE(SL1Profile, SYS_LIB_AUTO_EXPORT);
SYS_LIB_EXPORT(SL1ReadName, SL1Profile);
SYS_LIB_EXPORT(SL1Memory, SL1Profile);

static unsigned char pool[SCE_NP_MIN_POOL_SIZE] __attribute__((aligned(128)));
static int owns_np;
int OnModuleStart(unsigned int args, void *argp) { return SYS_PRX_RESIDENT; }
int OnModuleStop(unsigned int args, void *argp) { if (owns_np) { sceNpTerm(); owns_np=0; } return SYS_PRX_STOP_OK; }

/* Read an existing PSN session only. Never sign in or stop a service owned by Unity. */
int SL1ReadName(unsigned char *dest, int capacity)
{
    SceNpOnlineId id;
    int status, n;
    if (!dest || capacity < SCE_NET_NP_ONLINEID_MAX_LENGTH+1) return 0;
    dest[0] = 0;
    int result=sceNpManagerGetStatus(&status);
    if ((unsigned int)result == SCE_NP_ERROR_NOT_INITIALIZED) {
        result=sceNpInit(sizeof(pool), pool);
        if (!result) owns_np=1;
        else if ((unsigned int)result != SCE_NP_ERROR_ALREADY_INITIALIZED) return -1;
        result=sceNpManagerGetStatus(&status);
    }
    if (result != 0) return -1;
    if (status != SCE_NP_MANAGER_STATUS_ONLINE) return 0;
    if (sceNpManagerGetOnlineId(&id) != 0) return 0;
    for (n=0; n<SCE_NET_NP_ONLINEID_MAX_LENGTH && id.data[n]; ++n)
        dest[n] = (unsigned char)id.data[n];
    dest[n] = 0;
    return n;
}


/* Bytes assigned to the application's user pool or still available to allocate. */
int SL1Memory(int available) {
    sys_memory_info_t info;
    if (sys_memory_get_user_memory_size(&info)!=0) return -1;
    return (int)(available ? info.available_user_memory : info.total_user_memory);
}

#include <sys/prx.h>
#include <np.h>

SYS_MODULE_INFO(SL1Profile, 0, 1, 0);
SYS_MODULE_START(OnModuleStart);
SYS_MODULE_STOP(OnModuleStop);
SYS_LIB_DECLARE(SL1Profile, SYS_LIB_AUTO_EXPORT);
SYS_LIB_EXPORT(SL1ReadName, SL1Profile);

int OnModuleStart(unsigned int args, void *argp) { return SYS_PRX_RESIDENT; }
int OnModuleStop(unsigned int args, void *argp) { return SYS_PRX_STOP_OK; }

/* Use the current PSN session only. Never sign in, initialise or terminate NP. */
int SL1ReadName(unsigned char *dest, int capacity)
{
    SceNpOnlineId id;
    int status, n;
    if (!dest || capacity < SCE_NET_NP_ONLINEID_MAX_LENGTH+1) return 0;
    dest[0] = 0;
    if (sceNpManagerGetStatus(&status) != 0 || status != SCE_NP_MANAGER_STATUS_ONLINE) return 0;
    if (sceNpManagerGetOnlineId(&id) != 0) return 0;
    for (n=0; n<SCE_NET_NP_ONLINEID_MAX_LENGTH && id.data[n]; ++n)
        dest[n] = (unsigned char)id.data[n];
    dest[n] = 0;
    return n;
}

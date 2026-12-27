// Firebird 5.0 registers two system functions that its DSQL parser cannot
// spell. Issue a read-only request through the public Firebird client API.
// No SQL routine or UDF is created. The request has no relation operands.
#include <firebird/ibase.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static ISC_STATUS_ARRAY status;
static isc_db_handle db;
static isc_tr_handle tx;

static void check(ISC_STATUS rc)
{
    if (rc) {
        isc_print_status(status);
        exit(1);
    }
}

static long long observe(char direction, unsigned char value, unsigned char shift)
{
    // One signed INT64 result in message zero. Both arguments are positive
    // INT32 literals. The only variable name byte selects SHL or SHR.
    const unsigned char request[] = {
        blr_version5, blr_begin,
        blr_message, 0, 1, 0, blr_int64, 0,
        blr_send, 0, blr_assignment,
        blr_sys_function, 11, 'B','I','N','_','S','H',direction,'_','R','O','T', 2,
        blr_literal, blr_long, 0, value, 0, 0, 0,
        blr_literal, blr_long, 0, shift, 0, 0, 0,
        blr_parameter, 0, 0, 0,
        blr_end, blr_eoc
    };
    isc_req_handle handle = 0;
    ISC_INT64 result = 0;
    check(isc_compile_request2(status, &db, &handle, sizeof request, (const char *)request));
    check(isc_start_request(status, &handle, &tx, 0));
    check(isc_receive(status, &handle, 0, sizeof result, &result, 0));
    check(isc_release_request(status, &handle));
    return (long long)result;
}

int main(void)
{
    const char *password = getenv("FIREBIRD_ROOT_PASSWORD");
    if (!password || !*password || strlen(password)>255) {
        fputs("Missing disposable database configuration\n",stderr);
        return 1;
    }
    unsigned char dpb[12+255] = {
        isc_dpb_version1, isc_dpb_user_name, 6, 'S','Y','S','D','B','A',
        isc_dpb_password, (unsigned char)strlen(password)
    };
    memcpy(dpb+11, password, strlen(password));
    const char *path = "localhost:/var/lib/firebird/data/inventory.fdb";
    check(isc_attach_database(status, 0, path, &db, (short)(11+strlen(password)), (const char *)dpb));
    const unsigned char tpb[] = {isc_tpb_version3, isc_tpb_read, isc_tpb_concurrency, isc_tpb_wait};
    check(isc_start_transaction(status, &tx, 1, &db, (int)sizeof tpb, tpb));
    const char info[] = {isc_info_firebird_version, isc_info_end};
    char reply[257] = {0};
    check(isc_database_info(status, &db, sizeof info, info, sizeof reply - 1, reply));
    if (reply[0] != isc_info_firebird_version || !strstr(reply+5, "5.0.4.")) {
        fputs("Expected Firebird server 5.0.4\n",stderr);
        return 1;
    }
    puts("[");
    for (int i=0; i<2; ++i) {
        char dir = i ? 'R' : 'L';
        // v5.0.4 evlBinShift2 uses sizeof(SINT64) (8) as the
        // complementary shift base and does not mask the result.
        const unsigned int inputs[] = {2,12,128}, shifts[] = {1,2,1};
        long long results[3];
        for (int j=0; j<3; ++j) {
            unsigned int x=inputs[j], n=shifts[j];
            results[j] = observe(dir,x,n);
            unsigned int expected=i ? ((x << (8-n)) | (x >> n)) : ((x >> (8-n)) | (x << n));
            if (results[j] != expected) {
                fprintf(stderr,"BIN_SH%c_ROT(%u,%u) returned %lld, expected %u\n",dir,x,n,results[j],expected);
                return 1;
            }
        }
        printf("%s{\"name\":\"bin_sh%c_rot\",\"version\":\"5.0.4\",\"api\":\"blr_sys_function\","
               "\"samples\":[[2,1,%lld],[12,2,%lld],[128,1,%lld]]}\n",i ? "," : "",i?'r':'l',results[0],results[1],results[2]);
    }
    check(isc_rollback_transaction(status,&tx));
    check(isc_detach_database(status,&db));
    puts("]");
    return 0;
}

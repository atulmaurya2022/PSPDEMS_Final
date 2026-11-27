using EMS.WebApp.Data;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EMS.WebApp.Services
{
    public interface IAuditQueue
    {
        ValueTask QueueAuditLogAsync(SysAuditLog log);
        IAsyncEnumerable<SysAuditLog> ReadAllAsync(CancellationToken cancellationToken);
    }
}


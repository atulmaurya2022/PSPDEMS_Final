using EMS.WebApp.Data;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace EMS.WebApp.Services
{
    public class AuditQueue : IAuditQueue
    {
        private readonly Channel<SysAuditLog> _channel;

        public AuditQueue(int capacity = 10000)
        {
            var options = new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false
            };
            _channel = Channel.CreateBounded<SysAuditLog>(options);
        }

        public ValueTask QueueAuditLogAsync(SysAuditLog log)
        {
            return _channel.Writer.WriteAsync(log);
        }

        public IAsyncEnumerable<SysAuditLog> ReadAllAsync(CancellationToken cancellationToken)
        {
            return _channel.Reader.ReadAllAsync(cancellationToken);
        }
    }
}


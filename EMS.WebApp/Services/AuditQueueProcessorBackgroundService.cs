using EMS.WebApp.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EMS.WebApp.Services
{
    public class AuditQueueProcessorBackgroundService : BackgroundService
    {
        private readonly IAuditQueue _queue;
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<AuditQueueProcessorBackgroundService> _logger;

        public AuditQueueProcessorBackgroundService(
            IAuditQueue queue,
            IServiceProvider serviceProvider,
            ILogger<AuditQueueProcessorBackgroundService> logger)
        {
            _queue = queue;
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Audit Queue Processor Background Service is starting.");
            var batch = new List<SysAuditLog>();
            var lastFlushTime = DateTime.UtcNow;

            try
            {
                await foreach (var auditLog in _queue.ReadAllAsync(stoppingToken))
                {
                    batch.Add(auditLog);

                    // Flush if batch reaches 50 or if at least 2 seconds passed since last flush
                    if (batch.Count >= 50 || (DateTime.UtcNow - lastFlushTime).TotalSeconds >= 2)
                    {
                        await FlushBatchAsync(batch);
                        batch.Clear();
                        lastFlushTime = DateTime.UtcNow;
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Graceful shutdown
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in Audit Queue Processor Background Service");
            }
            finally
            {
                // Flush remaining items on shutdown
                if (batch.Count > 0)
                {
                    await FlushBatchAsync(batch);
                    batch.Clear();
                }
                _logger.LogInformation("Audit Queue Processor Background Service has stopped.");
            }
        }

        private async Task FlushBatchAsync(List<SysAuditLog> batch)
        {
            if (batch == null || batch.Count == 0) return;

            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                context.SysAuditLogs.AddRange(batch);
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to persist batch of {Count} audit log records", batch.Count);
            }
        }
    }
}


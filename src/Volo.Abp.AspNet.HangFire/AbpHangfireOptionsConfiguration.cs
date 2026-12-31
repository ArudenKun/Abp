using System;
using System.Linq;
using System.Text.RegularExpressions;
using Hangfire;
using Microsoft.Extensions.Options;

namespace Volo.Abp.AspNet.Hangfire;

public class AbpHangfireOptionsConfiguration : IPostConfigureOptions<AbpHangfireOptions>
{
    public void PostConfigure(string? name, AbpHangfireOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.DefaultQueuePrefix))
        {
            return;
        }

        var prefix = Regex.Replace(
            options.DefaultQueuePrefix.ToLower().Replace(".", "_"),
            "[^a-z0-9_-]",
            string.Empty
        );

        if (string.IsNullOrWhiteSpace(prefix))
        {
            throw new AbpException(
                $"The QueuesPrefix({options.DefaultQueuePrefix}) is not valid, " +
                "it must consist of lowercase letters, digits, underscore, and dash characters only."
            );
        }

        options.DefaultQueuePrefix = prefix.EnsureEndsWith('_');

        if (options.ServerOptions == null)
        {
            var queueName = options.DefaultQueuePrefix + "default";
            if (queueName.Length > options.MaxQueueNameLength)
            {
                throw new AbpException(
                    $"The maximum length of the Hangfire queue name({queueName}) is {options.MaxQueueNameLength}, " +
                    "Please configure the AbpHangfireOptions.DefaultQueuePrefix manually."
                );
            }

            options.ServerOptions = new BackgroundJobServerOptions
            {
                Queues = new[] { queueName }
            };
            options.DefaultQueue = queueName;
            return;
        }

        var queues = options.ServerOptions.Queues;
        for (var i = 0; i < queues.Length; i++)
        {
            var queueName = options.DefaultQueuePrefix + queues[i];
            if (queueName.Length > options.MaxQueueNameLength)
            {
                throw new AbpException(
                    $"The maximum length of the Hangfire queue name({queueName}) is {options.MaxQueueNameLength}, " +
                    "Please configure the AbpHangfireOptions.DefaultQueuePrefix manually."
                );
            }

            queues[i] = queueName;
        }

        var defaultQueue = queues.FirstOrDefault(q => q.EndsWith("default", StringComparison.Ordinal));
        if (string.IsNullOrWhiteSpace(defaultQueue))
        {
            defaultQueue = queues.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(defaultQueue))
            {
                throw new AbpException("There is no queue defined in the Hangfire configuration!");
            }
        }

        options.DefaultQueue = defaultQueue!;
    }
}

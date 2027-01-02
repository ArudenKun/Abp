using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Modularity;
using Volo.Abp.Sms;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

[DependsOn(typeof(AbpAspNetTestModule), typeof(AbpSmsModule))]
public class SmsTestModule : AbpModule
{
}

public class SmsTests
{
    [Fact]
    public void NullSmsSender_Should_Be_Registered_By_Default()
    {
        using var app = TestAppHelper.Create<SmsTestModule>();
        app.Initialize();

        var sender = app.ServiceProvider.GetRequiredService<ISmsSender>();

        Assert.IsType<NullSmsSender>(sender);
    }

    [Fact]
    public async Task Replaced_SmsSender_Should_Receive_Messages_And_Propagate_Failures()
    {
        var sender = new RecordingSmsSender();
        using var app = TestAppHelper.Create<SmsTestModule>(services =>
            services.Replace(ServiceDescriptor.Singleton<ISmsSender>(sender))
        );
        app.Initialize();

        var resolved = app.ServiceProvider.GetRequiredService<ISmsSender>();
        Assert.Same(sender, resolved);

        await resolved.SendAsync(new SmsMessage("+012345678901", "Hello SMS"));

        var message = Assert.Single(sender.Messages);
        Assert.Equal("+012345678901", message.PhoneNumber);
        Assert.Equal("Hello SMS", message.Text);

        sender.Exception = new InvalidOperationException("sms provider failure");
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => resolved.SendAsync(new SmsMessage("+012345678901", "Fail"))
        );
    }

    private sealed class RecordingSmsSender : ISmsSender
    {
        public List<SmsMessage> Messages { get; } = new();

        public Exception? Exception { get; set; }

        public Task SendAsync(SmsMessage smsMessage)
        {
            if (Exception != null)
            {
                throw Exception;
            }

            Messages.Add(smsMessage);
            return Task.CompletedTask;
        }
    }
}

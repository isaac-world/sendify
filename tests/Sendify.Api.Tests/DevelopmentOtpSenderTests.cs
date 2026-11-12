using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Sendify.Api.Otp;
using Sendify.Domain.Common;
using Sendify.Domain.ValueObjects;

namespace Sendify.Api.Tests;

public sealed class DevelopmentOtpSenderTests
{
    [Fact]
    public async Task Send_WhenEnvironmentIsDevelopment_LogsTheCodeAndLast4Only()
    {
        var logger = new ListLogger();
        var sender = new DevelopmentOtpSender(new TestEnvironment("Development"), logger);
        var phone = PhoneNumber.Parse("+994501234567").Value;

        await sender.SendAsync(phone, "123456", CancellationToken.None);

        var message = logger.Messages.Single();
        message.Should().Contain("123456");
        message.Should().Contain("4567");
        message.Should().NotContain("+994501234567");
    }

    [Fact]
    public async Task Send_WhenEnvironmentIsProduction_ThrowsWithoutTheCode()
    {
        var sender = new DevelopmentOtpSender(new TestEnvironment("Production"), new ListLogger());
        var phone = PhoneNumber.Parse("+994501234567").Value;

        var act = () => sender.SendAsync(phone, "123456", CancellationToken.None);

        var exception = await act.Should().ThrowAsync<OtpDeliveryUnavailableException>();
        exception.Which.Message.Should().Be(ErrorCodes.OtpDeliveryUnavailable);
        exception.Which.Message.Should().NotContain("123456");
        exception.Which.Message.Should().NotContain("+994");
    }

    private sealed class TestEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "Sendify.Api.Tests";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class ListLogger : ILogger<DevelopmentOtpSender>
    {
        public List<string> Messages { get; } = [];

        public IDisposable BeginScope<TState>(TState state)
            where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));

        private sealed class NullScope : IDisposable
        {
            public static NullScope Instance { get; } = new();

            public void Dispose()
            {
            }
        }
    }
}

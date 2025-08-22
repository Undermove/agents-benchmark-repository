using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using WireMock.Matchers;
using Xunit;

namespace LibraryLending.E2E.Tests.Infrastructure;

public class WireMockEmailFixture : IAsyncLifetime
{
    public WireMockServer Server { get; private set; } = null!;

    public Task InitializeAsync()
    {
        Server = WireMockServer.Start();
        // Default mapping: accept email send requests
        Server.Given(Request.Create().WithPath("/email/send").UsingPost())
              .RespondWith(Response.Create().WithStatusCode(HttpStatusCode.OK));
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        Server.Stop();
        Server.Dispose();
        return Task.CompletedTask;
    }

    public void SetTemporaryFailureOnce()
    {
        // Reset and configure a scenario: first call 503, subsequent calls 200
        Server.ResetMappings();

        const string scenario = "EmailSendOnceFails";

        Server
            .Given(Request.Create()
                .WithPath("/email/send")
                .UsingPost())
            .InScenario(scenario)
            .WhenStateIs("Start")
            .WillSetStateTo("FailedOnce")
            .RespondWith(Response.Create().WithStatusCode(HttpStatusCode.ServiceUnavailable));

        Server
            .Given(Request.Create()
                .WithPath("/email/send")
                .UsingPost())
            .InScenario(scenario)
            .WhenStateIs("FailedOnce")
            .RespondWith(Response.Create().WithStatusCode(HttpStatusCode.OK));
    }
}

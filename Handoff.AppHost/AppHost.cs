var builder = DistributedApplication.CreateBuilder(args);

var apiKey = builder.AddParameter("github-models-key",
    value: "github_pat_mysecret",
    secret: true);

var openai = builder.AddOpenAI("openai")
                    .WithApiKey(apiKey)
                    .WithEndpoint("https://models.github.ai/inference");

var agentService = builder.AddProject<Projects.Handoff_AgentService>("agentservice")
        .WithReference(openai)
        .WithHttpHealthCheck("/health");

var devui = builder.AddDevUI("devui")
    .WithAgentService(agentService, agents: [new("travel-booking", "Book hotel rooms and transport")])
    .WaitFor(agentService);

builder.Build().Run();

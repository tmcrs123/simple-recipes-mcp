using Amazon;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.Extensions.NETCore.Setup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddConsole(consoleLogOptions =>
{
    consoleLogOptions.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Services.AddDefaultAWSOptions(new AWSOptions()
{
    Region = RegionEndpoint.USEast1
});
builder.Services.AddAWSService<IAmazonDynamoDB>();

builder.Services.AddScoped<IDynamoDBContext>(provider =>
{
    var ddb = new DynamoDBContextBuilder();

    ddb.WithDynamoDBClient(() => provider.GetService<IAmazonDynamoDB>());

    return ddb.Build();
});

builder.Services.AddMcpServer()
.WithToolsFromAssembly()
.WithPromptsFromAssembly()
.WithResourcesFromAssembly()
.WithStdioServerTransport();

await builder.Build().RunAsync();
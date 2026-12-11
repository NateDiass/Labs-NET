using System;
using System.Text;
using ChatContracts;
using ChatServer;
using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Description;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

Console.OutputEncoding = Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);

builder.WebHost.UseUrls("http://localhost:8090");

builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton<ChatService>();

var app = builder.Build();

app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<ChatService>(options =>
    {
        options.DebugBehavior.IncludeExceptionDetailInFaults = true;
    });

    serviceBuilder.AddServiceEndpoint<ChatService, IChatService>(
        new BasicHttpBinding(),
        "/ChatService");

    var metadataBehavior = app.Services.GetRequiredService<ServiceMetadataBehavior>();
    metadataBehavior.HttpGetEnabled = true;
});

Console.WriteLine("======================================================");
Console.WriteLine("   CoreWCF Сервер мережевого чату запущено");
Console.WriteLine("   Адреса сервісу: http://localhost:8090/ChatService");
Console.WriteLine("   WSDL метадані:  http://localhost:8090/ChatService?wsdl");
Console.WriteLine("   Натисніть Ctrl+C для зупинки сервера");
Console.WriteLine("======================================================\n");

app.Run();

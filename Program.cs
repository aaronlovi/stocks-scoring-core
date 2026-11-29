using InnoAndLogic.Scoring.Data;
using Microsoft.Extensions.Logging;
using var loggerFactory = LoggerFactory.Create(builder => builder.AddSimpleConsole(o => o.SingleLine = true));
string cs = "Host=127.0.0.1;Port=55432;Username=postgres;Database=scoring_check";
SharedSchemaMigrations.Up(loggerFactory, cs);
Console.WriteLine("--- second run");
SharedSchemaMigrations.Up(loggerFactory, cs);

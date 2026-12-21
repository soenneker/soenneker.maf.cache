using Microsoft.Agents.AI;
using Microsoft.Extensions.Logging;
using Soenneker.Dictionaries.Singletons;
using Soenneker.Extensions.ValueTask;
using Soenneker.Maf.Cache.Abstract;
using Soenneker.Maf.Dtos.Options;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Maf.Cache;

/// <inheritdoc cref="IMafCache" />
public sealed class MafCache : IMafCache
{
    private static readonly Action<ILogger, string, string?, Exception?> _creating =
        LoggerMessage.Define<string, string?>(LogLevel.Information, default, "Creating a new AIAgent instance for id ({Id}), model ({ModelId})...");
    private static readonly Action<ILogger, string, Exception?> _initialized =
        LoggerMessage.Define<string>(LogLevel.Debug, default, "AIAgent instance ({Id}) has been initialized");
    private static readonly Action<ILogger, string, Exception?> _removing =
        LoggerMessage.Define<string>(LogLevel.Information, default, "Removing AIAgent instance ({Id})...");

    private readonly ILogger<MafCache> _logger;
    private readonly SingletonDictionary<AIAgent, MafOptions> _agents;

    public MafCache(ILogger<MafCache> logger)
    {
        _logger = logger;
        _agents = new SingletonDictionary<AIAgent, MafOptions>(CreateAgent);
    }

    private async ValueTask<AIAgent> CreateAgent(string id, MafOptions options, CancellationToken cancellationToken)
    {
        if (options?.AgentFactory == null)
            throw new ArgumentNullException(nameof(options), "MafOptions.AgentFactory must be set.");

        _creating(_logger, id, options.ModelId, null);

        AIAgent agent = await options.AgentFactory(options, cancellationToken)
                                     .NoSync();

        _initialized(_logger, id, null);
        return agent;
    }

    public ValueTask<AIAgent> Get(string id, MafOptions options, CancellationToken cancellationToken = default)
    {
        if (options?.AgentFactory == null)
            throw new ArgumentNullException(nameof(options), "MafOptions.AgentFactory must be set.");

        return _agents.Get(id, options, cancellationToken);
    }

    public ValueTask<bool> Remove(string id, CancellationToken cancellationToken = default)
    {
        _removing(_logger, id, null);
        return _agents.Remove(id, cancellationToken);
    }

    public ValueTask Clear(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Clearing AIAgent instances...");
        return _agents.Clear(cancellationToken);
    }

    public ValueTask<Dictionary<string, AIAgent>> GetAll(CancellationToken cancellationToken = default)
    {
        return _agents.GetAll(cancellationToken);
    }
}

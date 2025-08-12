// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Microsoft.Extensions.Options;
using Microsoft.Shared.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Microsoft.Extensions.AI;

/// <summary>Provides extension methods for working with Google Gemini services.</summary>
[Experimental("MEAI001")]
public static class GeminiExtensions
{
    /// <summary>Adds a Google Gemini text-to-image client to the service collection.</summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to add the client to.</param>
    /// <param name="configure">An optional callback to configure the <see cref="GeminiOptions"/>.</param>
    /// <param name="lifetime">The service lifetime. Defaults to <see cref="ServiceLifetime.Singleton"/>.</param>
    /// <returns>A <see cref="ImageGeneratorBuilder"/> that can be used to build a pipeline around the client.</returns>
    public static ImageGeneratorBuilder AddGeminiImageGenerator(
        this IServiceCollection services,
        Action<GeminiOptions>? configure = null,
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
    {
        _ = Throw.IfNull(services);

        if (configure is not null)
        {
            services.Configure(configure);
        }

        return services.AddImageGenerator(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<GeminiOptions>>().Value;
            
            if (string.IsNullOrWhiteSpace(options.Key))
            {
                throw new InvalidOperationException("Google Gemini API key is required. Configure it via GeminiOptions.Key.");
            }

            return new GeminiImageGenerator(options.Key, options.Model);
        }, lifetime);
    }

    /// <summary>Adds a Google Gemini text-to-image client to the service collection with configuration from a configuration section.</summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to add the client to.</param>
    /// <param name="configurationSection">The configuration section containing Google Gemini options.</param>
    /// <param name="lifetime">The service lifetime. Defaults to <see cref="ServiceLifetime.Singleton"/>.</param>
    /// <returns>A <see cref="ImageGeneratorBuilder"/> that can be used to build a pipeline around the client.</returns>
    public static ImageGeneratorBuilder AddGeminiImageGenerator(
        this IServiceCollection services,
        IConfigurationSection configurationSection,
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
    {
        _ = Throw.IfNull(services);
        _ = Throw.IfNull(configurationSection);

        services.Configure<GeminiOptions>(configurationSection);

        return services.AddImageGenerator(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<GeminiOptions>>().Value;
            
            if (string.IsNullOrWhiteSpace(options.Key))
            {
                throw new InvalidOperationException("Google Gemini API key is required. Configure it via GeminiOptions.Key or the configuration section.");
            }

            return new GeminiImageGenerator(options.Key, options.Model);
        }, lifetime);
    }

    /// <summary>Adds a keyed Google Gemini text-to-image client to the service collection.</summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to add the client to.</param>
    /// <param name="serviceKey">The key with which to associate the client.</param>
    /// <param name="configure">An optional callback to configure the <see cref="GeminiOptions"/>.</param>
    /// <param name="lifetime">The service lifetime. Defaults to <see cref="ServiceLifetime.Singleton"/>.</param>
    /// <returns>A <see cref="ImageGeneratorBuilder"/> that can be used to build a pipeline around the client.</returns>
    public static ImageGeneratorBuilder AddKeyedGeminiImageGenerator(
        this IServiceCollection services,
        object serviceKey,
        Action<GeminiOptions>? configure = null,
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
    {
        _ = Throw.IfNull(services);
        _ = Throw.IfNull(serviceKey);

        if (configure is not null)
        {
            services.Configure(configure);
        }

        return services.AddKeyedImageGenerator(serviceKey, serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<GeminiOptions>>().Value;
            
            if (string.IsNullOrWhiteSpace(options.Key))
            {
                throw new InvalidOperationException("Google Gemini API key is required. Configure it via GeminiOptions.Key.");
            }

            return new GeminiImageGenerator(options.Key, options.Model);
        }, lifetime);
    }

    /// <summary>Adds a Google Gemini text-to-image client to the host application builder.</summary>
    /// <param name="builder">The <see cref="IHostApplicationBuilder"/> to add the client to.</param>
    /// <param name="connectionName">The name of the connection string or configuration section containing Google Gemini options.</param>
    /// <param name="configureOptions">An optional callback to configure the <see cref="GeminiOptions"/>.</param>
    /// <param name="lifetime">The service lifetime. Defaults to <see cref="ServiceLifetime.Singleton"/>.</param>
    /// <returns>A <see cref="ImageGeneratorBuilder"/> that can be used to build a pipeline around the client.</returns>
    public static ImageGeneratorBuilder AddGeminiImageGenerator(
        this IHostApplicationBuilder builder,
        string connectionName,
        Action<GeminiOptions>? configureOptions = null,
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
    {
        _ = Throw.IfNull(builder);
        _ = Throw.IfNullOrWhitespace(connectionName);

        // First try to get it as a connection string, then as a configuration section
        var connectionString = builder.Configuration.GetConnectionString(connectionName);
        if (!string.IsNullOrEmpty(connectionString))
        {
            // If it's a connection string, parse it as the API key
            builder.Services.Configure<GeminiOptions>(options =>
            {
                options.Key = connectionString;
                configureOptions?.Invoke(options);
            });
        }
        else
        {
            // Otherwise, bind from configuration section
            var configurationSection = builder.Configuration.GetSection(connectionName);
            builder.Services.Configure<GeminiOptions>(configurationSection);
            
            if (configureOptions is not null)
            {
                builder.Services.Configure(configureOptions);
            }
        }

        return builder.Services.AddImageGenerator(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<GeminiOptions>>().Value;
            
            if (string.IsNullOrWhiteSpace(options.Key))
            {
                throw new InvalidOperationException($"Google Gemini API key is required. Configure it via connection string '{connectionName}' or configuration section '{connectionName}:Key'.");
            }

            return new GeminiImageGenerator(options.Key, options.Model);
        }, lifetime);
    }
}
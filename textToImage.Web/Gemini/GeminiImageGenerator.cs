// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Azure;
using GenerativeAI;
using GenerativeAI.Clients;
using GenerativeAI.Microsoft.Extensions;
using GenerativeAI.Types;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Shared.Diagnostics;
using OpenAI.Chat;
using System.IO;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using static System.Net.Mime.MediaTypeNames;

namespace Microsoft.Extensions.AI;

/// <summary>Represents an <see cref="IImageGenerator"/> for Google Gemini.</summary>
internal sealed class GeminiImageGenerator : IImageGenerator
{
    private string _apiKey;
    private string? _model;
    private readonly GenerativeModel _generativeModel;
    private readonly ImagenModel _imagenModel;

    private const string DefaultModel = "gemini-2.0-flash-preview-image-generation";

    /// <summary>Initializes a new instance of the <see cref="GeminiImageGenerator"/> class.</summary>
    /// <param name="httpClient">The HTTP client to use for requests.</param>
    /// <param name="apiKey">The API key for authentication.</param>
    /// <param name="model">The model to use for image generation. Defaults to "imagen-3.0-generate-001".</param>
    /// <param name="endpoint">The API endpoint. Defaults to the standard Google AI Studio endpoint.</param>
    /// <param name="disposeHttpClient">Whether to dispose the HttpClient when this instance is disposed.</param>
    /// <exception cref="ArgumentNullException"><paramref name="httpClient"/> or <paramref name="apiKey"/> is <see langword="null"/>.</exception>
    public GeminiImageGenerator(
        string apiKey, 
        string? model = null)
    {
        _apiKey = Throw.IfNullOrWhitespace(apiKey);
        _model = model ?? DefaultModel;
        var generativeModelId = _model;

        if (_model.Contains("imagen", StringComparison.OrdinalIgnoreCase))
        {
            _imagenModel = new GoogleAi(_apiKey!).CreateImageModel(_model);
            generativeModelId = DefaultModel;
        }
        _generativeModel = new GenerativeModel(_apiKey, generativeModelId);
    }

    /// <inheritdoc />
    public async Task<ImageGenerationResponse> GenerateAsync(ImageGenerationRequest request, ImageGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        _ = Throw.IfNull(request.Prompt);


        if (_imagenModel is not null && request?.OriginalImages?.Any() == false)
        {
            // Imagen does not currently support image->image
            var imagenRequest = ToImageGenRequest(request, options);
            var imagenResponse = await _imagenModel.GenerateImagesAsync(imagenRequest, cancellationToken).ConfigureAwait(false);
            return ToImageGenerationResponse(imagenResponse);
        }
        else if (_generativeModel is not null)
        {
            var contentRequest = ToGenerateContentRequest(request, options);
            var response = await _generativeModel.GenerateContentAsync(contentRequest, cancellationToken).ConfigureAwait(false);
            return ToImageGenerationResponse(response);
        }
        else
        {
            throw new InvalidOperationException("No valid model configured for image generation.");
        }
    }

    private ImageGenerationResponse ToImageGenerationResponse(GenerateImageResponse? imagenResponse)
    {
        var contents = imagenResponse!.Predictions!.Select(r =>
            new DataContent(Convert.FromBase64String(r.BytesBase64Encoded), r.MimeType))
            .ToList<AIContent>();

        return new ImageGenerationResponse(contents)
        {
            RawRepresentation = imagenResponse,
        };
    }

    private GenerateImageRequest ToImageGenRequest(ImageGenerationRequest request, ImageGenerationOptions? options)
    {
        List<ImageGenerationInstance> instances = new();
        instances.Add(new ImageGenerationInstance()
        {
            Prompt = request.Prompt,
        });

        var originalImage = request?.OriginalImages?.OfType<DataContent>().FirstOrDefault();
        if (originalImage is not null)
        {
            instances.Add(new ImageGenerationInstance()
            {
                Image = new ImageSource()
                {
                    BytesBase64Encoded = Convert.ToBase64String(originalImage.Data.ToArray()),
                },
            });
        }

        return new GenerateImageRequest()
        {
            Parameters = new ImageGenerationParameters()
            {
                SampleCount = options?.Count ?? 1,
            },
            Instances = instances,
        };
    }

    private ImageGenerationResponse ToImageGenerationResponse(GenerateContentResponse response)
    {
        var generatedContent = response.Candidates?.FirstOrDefault()?.Content;
        var contents = generatedContent?.Parts.ToAiContents();

        return new ImageGenerationResponse(contents)
        {
            RawRepresentation = response,
        };
    }

    private GenerateContentRequest ToGenerateContentRequest(ImageGenerationRequest request, ImageGenerationOptions? options)
    {
        _ = Throw.IfNull(request);
        _ = Throw.IfNull(request.Prompt);

        List<Part> parts = [new(request.Prompt)];

        var originalImage = request?.OriginalImages?.OfType<DataContent>().FirstOrDefault();
        if (originalImage is not null)
        {
            parts.Add(new Part
            {
                InlineData = new()
                {
                    Data = Convert.ToBase64String(originalImage.Data.ToArray()),
                    MimeType = originalImage.MediaType,
                }
            });
        }
        GenerateContentRequest contentRequest = new()
        { 
            GenerationConfig = new()
            {
                ResponseModalities = [Modality.TEXT, Modality.IMAGE],
            },
            Contents = [new Content() { Parts = parts }],
        };
        return contentRequest;
    }

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceType is null ? throw new ArgumentNullException(nameof(serviceType)) :
        serviceKey is not null ? null :
        serviceType.IsInstanceOfType(this) ? this :
        null;

    /// <inheritdoc />
    public void Dispose()
    {
    }
}
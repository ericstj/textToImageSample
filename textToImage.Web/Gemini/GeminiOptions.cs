// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace Microsoft.Extensions.AI;

/// <summary>Configuration options for Google Gemini text-to-image services.</summary>
[Experimental("MEAI001")]
public sealed class GeminiOptions
{
    /// <summary>Gets or sets the API key for authenticating with Google AI Studio.</summary>
    [Required]
    public string? Key { get; set; }

    /// <summary>Gets or sets the model to use for image generation.</summary>
    /// <remarks>If not specified, defaults to "imagen-3.0-generate-001".</remarks>
    public string? Model { get; set; }
}
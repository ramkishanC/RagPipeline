using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace RagPipeline.Infrastructure.Models.Ollama
{
    public class OllamaChatMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }
}

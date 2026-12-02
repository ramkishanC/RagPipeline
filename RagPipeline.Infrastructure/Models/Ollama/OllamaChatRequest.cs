using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace RagPipeline.Infrastructure.Models.Ollama
{
    public class OllamaChatRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("messages")]
        public List<OllamaChatMessage> Messages { get; set; } = [];

        [JsonPropertyName("stream")]
        public bool Stream { get; set; }
    }
}

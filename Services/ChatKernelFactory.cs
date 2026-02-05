using System;
using System.Net.Http;
using Microsoft.SemanticKernel;

namespace CSharpDesktopLLMChatBot.Services;

public enum ChatProvider
{
    OpenAI,
    Ollama
}

public static class ChatKernelFactory
{
    public static Kernel CreateKernel(
        ChatProvider provider,
        string modelId,
        string? openAIApiKey,
        string? ollamaEndpoint = null)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            throw new ArgumentException("Model boş olamaz.", nameof(modelId));
        }

        var builder = Kernel.CreateBuilder();

        switch (provider)
        {
            case ChatProvider.OpenAI:
                if (string.IsNullOrWhiteSpace(openAIApiKey))
                {
                    // Ortam değişkeninden de dene
                    openAIApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
                }

                if (string.IsNullOrWhiteSpace(openAIApiKey))
                {
                    throw new InvalidOperationException("OpenAI kullanmak için bir API anahtarı girmeniz gerekiyor.");
                }

                builder.AddOpenAIChatCompletion(
                    modelId: modelId,
                    apiKey: openAIApiKey);
                break;

            case ChatProvider.Ollama:
                var endpoint = string.IsNullOrWhiteSpace(ollamaEndpoint)
                    ? "http://localhost:11434"
                    : ollamaEndpoint;

                var httpClient = new HttpClient
                {
                    BaseAddress = new Uri(endpoint)
                };

                // Ollama, OpenAI uyumlu endpoint sağladığı için OpenAI connector'u ile kullanılabilir.
                builder.AddOpenAIChatCompletion(
                    modelId: modelId,
                    apiKey: "ollama", // Ollama için gerçek bir API key gerekmiyor
                    httpClient: httpClient);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(provider), provider, "Desteklenmeyen sağlayıcı.");
        }

        return builder.Build();
    }
}



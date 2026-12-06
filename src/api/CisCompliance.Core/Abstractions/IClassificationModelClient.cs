namespace CisCompliance.Core.Abstractions;

// Summary:
// Interface defining contract for a classification model client sending
//  prompt payloads to a classification model and receiving structured 
//  JSON responses.
// The jsonSchema is a plain string to keep Core free of any dependency on 
//  the OpenAI package or types; the Service implementation in 
//  Infrastructure (ClasssificationService) is the only place that knows 
// about OpenAI types.

public interface IClassificationModelClient
{
    Task<string> GetClassificationCompletionAsync(
        string systemPrompt,
        string userMessage,
        string jsonSchema,
        string schemaName,
        CancellationToken cancellationToken = default);
}

namespace CisCompliance.Core.Abstractions;

// Summary:
// Interface defining contract for an extraction model client sending
//  prompt payloads (uploaded invoice file) to an extraction model and 
//  receiving structured JSON responses. 
//  
public interface IExtractionModelClient
{
    Task<string> GetExtractionCompletionAsync(
        string systemPrompt,
        string userInstruction,
        byte[] fileBytes,
        string mediaType,
        string fileName,
        string jsonSchema,
        string schemaName,
        CancellationToken cancellationToken = default);
}

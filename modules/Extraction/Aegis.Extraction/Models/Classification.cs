using Aegis.Contracts.Models;

namespace Aegis.Extraction.Models;

// What the LLM returns in step 1 (4.2): the type of one document. Internal to module 4.
public record Classification(DocumentType DocumentType);

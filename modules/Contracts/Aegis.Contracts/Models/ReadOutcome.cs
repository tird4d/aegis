namespace Aegis.Contracts.Models;

// How reading one file went (2.3–2.5). Exactly one value per file.
public enum ReadOutcome
{
    Ok,          // text was read
    NoText,      // e.g. a photo of the damage: no text inside (2.3)
    LowQuality,  // very little text, e.g. a blurry scan; the agent may ask for a better copy (2.5)
    Unreadable,  // permanent error, e.g. broken or password-protected PDF; Reason says why (2.4)
}

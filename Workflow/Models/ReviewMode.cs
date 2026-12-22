namespace Workflow.Models;

/// <summary>
/// How a task reviews its specification and plan before the implementation: the classic Review
/// (Vereinfachen, Review, Review umsetzen) or the five-step Challenge. Selects the pipeline in
/// <see cref="PhasePipeline"/>.
/// </summary>
public enum ReviewMode
{
    /// <summary>Spezifikation, Vereinfachen, Review, Review umsetzen, Implementierung.</summary>
    Review,

    /// <summary>
    /// Spezifikation, Rekonstruktion, Angriff, Widerlegung, Resolvement, Vereinfachen, Implementierung.
    /// </summary>
    Challenge,
}

using System.Collections.Immutable;
using EdiX.Definition;

namespace EdiX.Parsing.Internal;

/// <summary>
/// Materializes loop structures from flat segment lists using transaction schemas.
/// </summary>
internal static class LoopMaterializer
{
    /// <summary>
    /// Materializes loops from a flat segment list using the provided definition.
    /// </summary>
    /// <param name="segments">The flat list of transaction body segments (excluding ST/SE or UNH/UNT).</param>
    /// <param name="definition">The transaction definition defining loop structure.</param>
    /// <returns>The materialized loop collection, or null if definition is null.</returns>
    internal static EdiLoopCollection? Materialize(
        ImmutableArray<EdiSegment> segments,
        EdiTransactionDefinition? definition)
    {
        if (definition == null || definition.Loops.Length == 0)
            return null;

        var loops = MaterializeLoops(segments, definition.Loops, 0, segments.Length);
        return new EdiLoopCollection(loops);
    }

    /// <summary>
    /// Recursively materializes loops from a segment range.
    /// </summary>
    private static ImmutableArray<EdiLoop> MaterializeLoops(
        ImmutableArray<EdiSegment> segments,
        ImmutableArray<EdiLoopDefinition> loopDefinitions,
        int startIndex,
        int endIndex)
    {
        if (loopDefinitions.Length == 0 || startIndex >= endIndex)
            return ImmutableArray<EdiLoop>.Empty;

        var loops = ImmutableArray.CreateBuilder<EdiLoop>();
        int currentIndex = startIndex;

        while (currentIndex < endIndex)
        {
            // Find which loop definition (if any) matches the current segment
            EdiLoopDefinition? matchedDefinition = null;
            foreach (var loopDefinition in loopDefinitions)
            {
                if (segments[currentIndex].Id == loopDefinition.TriggerSegmentId)
                {
                    matchedDefinition = loopDefinition;
                    break;
                }
            }

            if (matchedDefinition == null)
            {
                // Segment doesn't trigger any loop - skip it
                currentIndex++;
                continue;
            }

            // Collect segments for this loop iteration
            int loopStartIndex = currentIndex;
            currentIndex++; // Move past trigger segment

            // Continue collecting segments until we hit:
            // 1. Another trigger for this loop (new iteration)
            // 2. A trigger for a different loop at this level
            // 3. A segment not in this loop's definition
            // 4. End of segment range
            while (currentIndex < endIndex)
            {
                var currentSegId = segments[currentIndex].Id;

                // Check if this segment triggers a new iteration of the same loop
                if (currentSegId == matchedDefinition.TriggerSegmentId)
                    break;

                // Check if this segment triggers a different loop at this level
                bool triggersOtherLoop = false;
                foreach (var otherDefinition in loopDefinitions)
                {
                    if (otherDefinition != matchedDefinition && currentSegId == otherDefinition.TriggerSegmentId)
                    {
                        triggersOtherLoop = true;
                        break;
                    }
                }
                if (triggersOtherLoop)
                    break;

                // Check if this segment is in the loop's allowed segment list
                if (!matchedDefinition.SegmentIds.Contains(currentSegId))
                    break;

                currentIndex++;
            }

            // Extract segments for this loop iteration
            int loopLength = currentIndex - loopStartIndex;
            var loopSegments = segments.AsSpan().Slice(loopStartIndex, loopLength).ToImmutableArray();

            // Materialize child loops
            var childLoops = EdiLoopCollection.Empty;
            if (matchedDefinition.ChildLoops.Length > 0)
            {
                var childLoopList = MaterializeLoops(
                    loopSegments,
                    matchedDefinition.ChildLoops,
                    0,
                    loopSegments.Length);
                
                if (childLoopList.Length > 0)
                    childLoops = new EdiLoopCollection(childLoopList);
            }

            // Calculate iteration number (1-based)
            int iteration = loops.Count(l => l.LoopId == matchedDefinition.LoopId) + 1;

            loops.Add(new EdiLoop(
                matchedDefinition.LoopId,
                iteration,
                loopSegments,
                childLoops));
        }

        return loops.ToImmutable();
    }
}
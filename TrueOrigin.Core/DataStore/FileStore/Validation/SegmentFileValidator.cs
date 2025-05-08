using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore.Validation
{
    internal class SegmentFileValidator
    {
        // TODO Consistency checks
        // Iterate through the records and check if header details are correct
        // Check if the segment file is "sealed" (last bucket is 00:00 next day and offset is end of file)
        // Check if all elements in the last bucket has the same timestamp
        // Check if all records are ordered by timestamp
        internal ValidationResult Validate(SegmentFile segmentFile)
        {
            return ValidationResult.ValidResult;
        }
    }
}

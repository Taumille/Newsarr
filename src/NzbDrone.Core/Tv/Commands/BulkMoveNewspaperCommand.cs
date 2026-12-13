using System;
using System.Collections.Generic;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.Tv.Commands
{
    public class BulkMoveNewspaperCommand : Command
    {
        public List<BulkMoveNewspaper> Newspaper { get; set; }
        public string DestinationRootFolder { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;
    }

    public class BulkMoveNewspaper : IEquatable<BulkMoveNewspaper>
    {
        public int NewspaperId { get; set; }
        public string SourcePath { get; set; }

        public bool Equals(BulkMoveNewspaper other)
        {
            if (other == null)
            {
                return false;
            }

            return NewspaperId.Equals(other.NewspaperId);
        }

        public override bool Equals(object obj)
        {
            if (obj == null)
            {
                return false;
            }

            if (obj.GetType() != GetType())
            {
                return false;
            }

            return NewspaperId.Equals(((BulkMoveNewspaper)obj).NewspaperId);
        }

        public override int GetHashCode()
        {
            return NewspaperId.GetHashCode();
        }
    }
}

import React from 'react';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import NewspaperIndexTags from 'Newspaper/Index/NewspaperIndexTags';

interface TagsCellProps {
  className: string;
  tags: number[];
}

function TagsCell({ className, tags }: TagsCellProps) {
  return (
    <VirtualTableRowCell className={className}>
      <NewspaperIndexTags tags={tags} />
    </VirtualTableRowCell>
  );
}

export default TagsCell;

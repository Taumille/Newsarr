import React from 'react';
import { useTagList } from 'Tags/useTags';
import TagList from './TagList';

interface NewspaperTagListProps {
  tags: number[];
}

function NewspaperTagList({ tags }: NewspaperTagListProps) {
  const tagList = useTagList();

  return <TagList tags={tags} tagList={tagList} />;
}

export default NewspaperTagList;

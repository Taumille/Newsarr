import React from 'react';
import Label from 'Components/Label';
import { kinds, sizes } from 'Helpers/Props';
import { useSingleNewspaper } from 'Newspaper/useNewspaper';
import { useTagList } from 'Tags/useTags';
import sortByProp from 'Utilities/Array/sortByProp';

interface NewspaperTagsProps {
  newspaperId: number;
}

function NewspaperTags({ newspaperId }: NewspaperTagsProps) {
  const newspaper = useSingleNewspaper(newspaperId)!;
  const tagList = useTagList();

  const tags = newspaper.tags
    .map((tagId) => tagList.find((tag) => tag.id === tagId))
    .filter((tag) => !!tag)
    .sort(sortByProp('label'))
    .map((tag) => tag.label);

  return (
    <div>
      {tags.map((tag) => {
        return (
          <Label key={tag} kind={kinds.INFO} size={sizes.LARGE}>
            {tag}
          </Label>
        );
      })}
    </div>
  );
}

export default NewspaperTags;

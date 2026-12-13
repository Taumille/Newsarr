import React from 'react';
import Link, { LinkProps } from 'Components/Link/Link';
import getNewspaperPath from 'Utilities/Newspaper/getNewspaperPath';

export interface NewspaperTitleLinkProps extends LinkProps {
  newspaperId: number;
  titleSlug: string;
  title: string;
}

export default function NewspaperTitleLink({
  newspaperId,
  titleSlug,
  title,
  ...linkProps
}: NewspaperTitleLinkProps) {
  const link = getNewspaperPath({ id: newspaperId, titleSlug });

  return (
    <Link to={link} {...linkProps}>
      {title}
    </Link>
  );
}

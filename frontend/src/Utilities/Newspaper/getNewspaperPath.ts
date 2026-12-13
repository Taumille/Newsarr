import Newspaper from 'Newspaper/Newspaper';

function getNewspaperPath({ id, titleSlug }: Pick<Newspaper, 'id' | 'titleSlug'>) {
  return `/newspaper/${titleSlug}/${id}`;
}

export default getNewspaperPath;

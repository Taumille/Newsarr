import React, { useEffect } from 'react';
import { useNavigate, useParams } from 'react-router';
import NotFound from 'Components/NotFound';
import usePrevious from 'Helpers/Hooks/usePrevious';
import useNewspaper from 'Newspaper/useNewspaper';
import getNewspaperPath from 'Utilities/Newspaper/getNewspaperPath';
import translate from 'Utilities/String/translate';
import NewspaperDetails from './NewspaperDetails';

function NewspaperDetailsPage() {
  const { data: allNewspaper } = useNewspaper();
  const { newspaperId: newspaperIdParam, titleSlug } = useParams<{
    newspaperId?: string;
    titleSlug: string;
  }>();
  const navigate = useNavigate();

  const newspaper = newspaperIdParam
    ? allNewspaper.find((newspaper) => newspaper.id === Number(newspaperIdParam))
    : allNewspaper.find((newspaper) => newspaper.titleSlug === titleSlug);

  const newspaperId = newspaper?.id;
  const previousNewspaperId = usePrevious(newspaperId);
  const previousNewspaperIdParam = usePrevious(newspaperIdParam);

  useEffect(() => {
    if (newspaper) {
      if (!newspaperIdParam || newspaper.titleSlug !== titleSlug) {
        navigate(getNewspaperPath(newspaper), { replace: true });
      }

      return;
    }

    if (
      previousNewspaperId !== undefined &&
      newspaperIdParam === previousNewspaperIdParam
    ) {
      navigate('/');
    }
  }, [
    newspaper,
    newspaperIdParam,
    titleSlug,
    previousNewspaperId,
    previousNewspaperIdParam,
    navigate,
  ]);

  if (!newspaper) {
    return <NotFound message={translate('NewspaperCannotBeFound')} />;
  }

  return <NewspaperDetails newspaperId={newspaper.id} />;
}

export default NewspaperDetailsPage;

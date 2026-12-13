import { AlternateTitle } from 'Newspaper/Newspaper';

function filterAlternateTitles(
  alternateTitles: AlternateTitle[],
  newspaperTitle: string | null,
  useSceneNumbering: boolean
) {
  const titles: AlternateTitle[] = [];

  if (alternateTitles) {
    alternateTitles.forEach((alternateTitle) => {
      if (
        alternateTitle.sceneOrigin === 'unknown' ||
        alternateTitle.sceneOrigin === 'unknown:tvdb'
      ) {
        return;
      }

      if (alternateTitle.sceneOrigin === 'mixed') {
        // For now filter out 'mixed' from the UI, the user will get a rejection
        // during a manual search.
        return;
      }

      if (alternateTitle.title === newspaperTitle) {
        return;
      }

      if (alternateTitle.sceneOrigin && !useSceneNumbering) {
        return;
      }

      titles.push(alternateTitle);
    });
  }

  return titles;
}

export default filterAlternateTitles;

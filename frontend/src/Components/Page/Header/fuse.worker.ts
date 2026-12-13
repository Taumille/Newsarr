// eslint-disable filenames/match-exported

import Fuse from 'fuse.js';
import { SuggestedNewspaper } from './NewspaperSearchInput';

const fuseOptions = {
  shouldSort: true,
  includeMatches: true,
  ignoreLocation: true,
  threshold: 0.3,
  maxPatternLength: 32,
  minMatchCharLength: 1,
  keys: [
    'title',
    'alternateTitles.title',
    'translations.title',
    'tvdbId',
    'tvMazeId',
    'imdbId',
    'tmdbId',
    'tags.label',
  ],
};

let newspaper: SuggestedNewspaper[] = [];
let fuse: Fuse<SuggestedNewspaper> | null = null;

function getSuggestions(value: string) {
  const limit = 10;
  let suggestions = [];

  if (value.length === 1) {
    for (let i = 0; i < newspaper.length; i++) {
      const s = newspaper[i];

      if (s.firstCharacter === value.toLowerCase()) {
        suggestions.push({
          item: newspaper[i],
          indices: [[0, 0]],
          matches: [
            {
              value: s.title,
              key: 'title',
            },
          ],
          refIndex: 0,
        });

        if (suggestions.length > limit) {
          break;
        }
      }
    }
  } else {
    fuse ??= new Fuse(newspaper, fuseOptions);
    suggestions = fuse.search(value, { limit });
  }

  return suggestions;
}

onmessage = function (e) {
  if (!e) {
    return;
  }

  if ('newspaper' in e.data) {
    newspaper = e.data.newspaper;
    fuse = null;
    return;
  }

  const { value } = e.data;

  const suggestions = getSuggestions(value);

  const results = {
    value,
    suggestions,
  };

  self.postMessage(results);
};

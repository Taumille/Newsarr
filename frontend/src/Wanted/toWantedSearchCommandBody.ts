import { NewCommandBody } from 'Commands/Command';
import { PropertyFilter } from 'Filters/Filter';

export interface WantedSearchCommandBody extends NewCommandBody {
  name: string;
  newspaperIds?: number[];
  qualityProfileIds?: number[];
  newspaperType?: string[];
  newspaperTags?: number[];
  quality?: number[];
}

const toWantedSearchCommandBody = (
  name: string,
  filters: PropertyFilter[]
): WantedSearchCommandBody => {
  const body: WantedSearchCommandBody = { name };

  for (const f of filters) {
    const value = Array.isArray(f.value) ? f.value : [f.value];

    if (f.key === 'newspaperIds') {
      body.newspaperIds = value as number[];
    } else if (f.key === 'qualityProfileIds') {
      body.qualityProfileIds = value as number[];
    } else if (f.key === 'newspaperType') {
      body.newspaperType = value as string[];
    } else if (f.key === 'newspaperTags') {
      body.newspaperTags = value as number[];
    } else if (f.key === 'quality') {
      body.quality = value as number[];
    }
  }

  return body;
};

export default toWantedSearchCommandBody;

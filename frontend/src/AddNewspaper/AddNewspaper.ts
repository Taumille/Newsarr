import Language from 'Language/Language';
import Newspaper from 'Newspaper/Newspaper';

interface Folder {
  language: Language;
  folder: string;
}

interface AddNewspaper extends Newspaper {
  folder: string;
  folders: Folder[];
  isExcluded: boolean;
}

export default AddNewspaper;

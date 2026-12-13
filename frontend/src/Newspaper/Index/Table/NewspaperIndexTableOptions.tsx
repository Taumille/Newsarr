import React, { useCallback } from 'react';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { inputTypes } from 'Helpers/Props';
import {
  setNewspaperTableOptions,
  useNewspaperTableOptions,
} from 'Newspaper/newspaperOptionsStore';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';

function NewspaperIndexTableOptions() {
  const { showBanners, showSearchAction } = useNewspaperTableOptions();

  const handleTableOptionChange = useCallback(
    ({ name, value }: InputChanged<boolean>) => {
      setNewspaperTableOptions({
        [name]: value,
      });
    },
    []
  );

  return (
    <>
      <FormRow>
        <FormLabel>{translate('ShowBanners')}</FormLabel>
        <FormInputHelpText text={translate('ShowBannersHelpText')} />
        <FormInput
          type={inputTypes.CHECK}
          name="showBanners"
          value={showBanners}
          onChange={handleTableOptionChange}
        />
      </FormRow>
      <FormRow>
        <FormLabel>{translate('ShowSearch')}</FormLabel>
        <FormInputHelpText text={translate('ShowSearchHelpText')} />
        <FormInput
          type={inputTypes.CHECK}
          name="showSearchAction"
          value={showSearchAction}
          onChange={handleTableOptionChange}
        />
      </FormRow>
    </>
  );
}

export default NewspaperIndexTableOptions;

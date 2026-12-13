#!/bin/bash

outputFolder=_output
artifactsFolder=_artifacts
uiFolder="$outputFolder/UI"
framework="${FRAMEWORK:=net10.0}"

rm -rf $artifactsFolder
mkdir $artifactsFolder

for runtime in _output/*
do
  name="${runtime##*/}"
  folderName="$runtime/$framework"
  newsarrFolder="$folderName/Newsarr"
  archiveName="Newsarr.$BRANCH.$NEWSARR_VERSION.$name"

  if [[ "$name" == 'UI' ]]; then
    continue
  fi
    
  echo "Creating package for $name"

  echo "Copying UI"
  cp -r $uiFolder $newsarrFolder
  
  echo "Setting permissions"
  find $newsarrFolder -name "ffprobe" -exec chmod a+x {} \;
  find $newsarrFolder -name "Newsarr" -exec chmod a+x {} \;
  find $newsarrFolder -name "Newsarr.Update" -exec chmod a+x {} \;
  
  if [[ "$name" == *"osx"* ]]; then
    echo "Creating macOS package"
      
    packageName="$name-app"
    packageFolder="$outputFolder/$packageName"
      
    rm -rf $packageFolder
    mkdir $packageFolder
      
    cp -r distribution/macOS/Newsarr.app $packageFolder
    mkdir -p $packageFolder/Newsarr.app/Contents/MacOS
      
    echo "Copying Binaries"
    cp -r $newsarrFolder/* $packageFolder/Newsarr.app/Contents/MacOS
      
    echo "Removing Update Folder"
    rm -r $packageFolder/Newsarr.app/Contents/MacOS/Newsarr.Update
              
    echo "Packaging macOS app Artifact"
    (cd $packageFolder; zip -rq "../../$artifactsFolder/$archiveName-app.zip" ./Newsarr.app)
  fi

  echo "Packaging Artifact"
  if [[ "$name" == *"linux"* ]] || [[ "$name" == *"osx"* ]] || [[ "$name" == *"freebsd"* ]]; then
    tar -zcf "./$artifactsFolder/$archiveName.tar.gz" -C $folderName Newsarr
	fi
    
  if [[ "$name" == *"win"* ]]; then
    if [ "$RUNNER_OS" = "Windows" ]
      then
        (cd $folderName; 7z a -tzip "../../../$artifactsFolder/$archiveName.zip" ./Newsarr)
      else
      (cd $folderName; zip -rq "../../../$artifactsFolder/$archiveName.zip" ./Newsarr)
    fi
	fi
done

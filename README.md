# PO Lengthier Text Author #

PO Lengthier Text Author (POLenTA) is a tool for creating a new `.po` file for a fake language that includes the longest translation of each text from a set of `.po` files.

The aim is to help the UI/UX and QA departments of companies who use `.po` files in their localization pipeline, especially videogame developers using Unreal Engine. 

Since longer translations take up more space, you can then import this fake language into your application to test the worst case for your UI/UX in a single run, without the need to constantly change the language from the settings.

Please note that the generated scenario may be worse than the real ones. If your UI can handle this well, you're good to go.

If used in `FontBased` mode, POLenTA will also find characters that aren't supported by the specified font files.

POLenTA takes its name from a food of Northern Italy, its developer's homeland. [https://en.wikipedia.org/wiki/Polenta](https://en.wikipedia.org/wiki/Polenta)

# Table of Contents
*  [How to](#How-to)
*  [Setting.ini configuration](#Setting.ini-configuration)
    *  [Project section](#Project-section)
    *  [Cultures section](#Cultures-section)
    *  [POLenTA section](#POLenTA-section)
    *  [Fallback fonts section](#Fallback-fonts-section)
    *  [Culture specific fonts section](#Culture-specific-fonts-section)
*  [Console arguments](#Console-arguments)
*  [Credits and licenses](#Credits-and-licenses)

---
## How to ##

POLenTA is a C# console application for Windows that requires .NET 6.0 or higher. 

1. Go to [https://dotnet.microsoft.com/en-us/download/dotnet/6.0](https://dotnet.microsoft.com/en-us/download/dotnet/6.0)
2. Find section `.NET Desktop Runtime`
3. Download x64 Windows installer
4. Run the installer

C# is not the developer's primary language, so code style and architectural choices may be less than ideal.

POLenTA lifecycle is made up of these step:

1. Read settings from ini file
2

A log file will be created for each run. Contains info about the scanned files, problems or errors that may occur and some statistics.
Most, but not all, of the information will also appear in the application window.

To avoid showing the application window or creating the log file, see the Console Arguments section.

---
## Setting.ini configuration ##

POLenTA uses Settings.ini to know what to do.

### Project section ###

In Unreal Engine, the localization folder path is usually 
``
LocalizationFolder = C:\{My game folder path}\Content\Localization
``

<br />
In Unreal Engine, you can find the game localization targets in the Localization Dashboard.

![Targets](TODO add screenshot)

Add a comma (and optionally also a space character) between each item of `LocalizationTargets`.  
``
LocalizationTargets = Game,Dialogues
``


### Cultures section ###
You must specify the default and output culture and at least one language to compare against, using culture codes.

[Here](https://gist.github.com/hikalkan/afe23b47c30fea418f607561d277c510) you can find the list of all culture codes.

Add a comma (and optionally also a space character) between each item of `CompareCultures`.  
``
CompareCultures = cs,de,es-ES,fr,it,ja,ko,pt-BR,ru,zh-Hans,zh-Hant
``

POLenTA will use the culture codes to generate working folder paths in this way:  
``
{LocalizationFolder}\{LocalizationTarget}\{CultureCode}\
``

This is the expected folder tree for the localization in Unreal Engine.  
<br />
```
├── Localization
│   ├── TargetA
│   │   ├── en
│   │   │   ├── TargetA.po
│   │   ├── it
│   │   │   │── TargetA.po  
│   │   ├── ja
│   │   │   ├── TargetA.po
│   ├── TargetB
│   │   ├── en
│   │   │   ├── TargetB.po
│   │   ├── it
│   │   │   ├── TargetB.po
│   │   ├── ja
│   │   │   ├── TargetB.po
```

The output folder will be automatically created if missing.



### POLenTA section ###

POLenTA provides two ways to calculate to the length of a translation:

* `NumChars` simply counts the number of the characters in the string
* `FontBased` sums the rendered glyph size of each character, so you need to provide at least one font file.

Set the chosen mode into the `TextLengthCalculatorType` property.  
``
TextLengthCalculatorType = NumChars
``

<br /> 
`DefaultFont` is an optional property used only for font based length calculator.

It allows you to specify the default font used in the project. The value of the property is the font file path.  
Like in Unreal Engine, it makes no sense to specify a scaling factor for the default font, it will simply be 1.0.  
``
DefaultFont = C:\Windows\Fonts\Arial\arial.ttf
``


### Fallback fonts section (FontBased only) ###

It allows you to specify the fallback fonts to look for if a character glyph cannot be found in default and culture specific fonts.  

The ```name``` of the property is **NOT** important.  
The ```value``` is the font file path, optionally followed by its scaling factor (default is 1.0).

E.g. for CJK characters fallback with scaling factor of 1.5 is  
``
FF_CJK = C:\{My folder path}\Fonts\Noto\SimplifiedChinese\NotoSansSC-Medium.otf, 1.5
``

Don't forget the comma between the file path and the scaling factor!


### Culture specific fonts section (FontBased only) ###

It allows you to specify the font used for a culture and (optionally) its scaling factor.  
You can't specify a specific font only for a characters subset, like in Unreal Engine.

The ```name``` of the property is the culture code.  
The ```value``` is the font file path, optionally followed by its scaling factor (default is 1.0).  

E.g. for Japanese with scaling factor of 1.5 is  
``
ja = C:\{My folder path}\Fonts\Noto\Japanese\NotoSansJP-Medium.otf, 1.5
``

Don't forget the comma between the file path and the scaling factor!


---
## Console arguments ##

POLenTA supports some console arguments to better fit your pipeline:

* `-NoLogFile` will skip the creation of the log file (you can still read part of the log output in the console window);
* `-HideWindow` will hide the console window.

The case of the characters of the console argument is **not** important.

Applying both `-NoLogFile` and `-HideWindow` won't give any information of the execution but will simply generate the output culture files.


---
## Credits and licenses ##

POLenTA is licensed under the MIT NON-AI License (see [LICENSE](https://bitbucket.org/MicheleCaovilla/polenta/src/master/LICENSE.txt)).

POLenTA uses the following libraries:

* [Karambolo.PO](https://github.com/adams85/po) (MIT License)
* [IniFile.NET](https://github.com/JeevanJames/IniFile) (Apache License 2.0)
* [NLog](https://github.com/nlog/NLog) (BSD 3-Clause License)

The respective licenses can be found in the [Licenses](https://bitbucket.org/MicheleCaovilla/polenta/src/master/Licenses/) folder.

POLenTA's icon is based on [this](https://www.flaticon.com/free-icons/cornmeal) free image.

A sincere thank you to their creators, without whom it POLenTA would not have been possible.
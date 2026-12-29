---
layout: default
title: Changelog
---

# Changelog

All notable changes to TinyIcon are documented in this file.

## v1.2.0 - 2026-12-29

### User-Visible Changes

- Added command to import an image into a single sub-image
- Added a prompt before saving an icon with empty sub-images
- Added the filename to the window title
- Added support for running on .NET 11 when .NET 10 is not installed
- Changed dropping an image on a preview to import it into that sub-image only
- Changed the Save dialog to suggest the current filename
- Changed importing to keep the exact pixels of images that already have the size of a sub-image
- Fixed previews in the sub-image list cutting off the edges of the image

### Internal Changes

- Added the repository URL to the assembly metadata
- Added running the tests on .NET 11 in CI
- Changed debug info to be embedded in the DLL instead of a separate `.pdb` file
- Changed GitHub Actions builds to be reproducible

### Dependency Updates

- Bumped Microsoft.NET.Test.Sdk from 18.12.0 to 18.13.0

## v1.1.1 - 2026-12-05

### User-Visible Changes

- Added opening an icon passed on the command line
- Changed New Icon dialog to hide the legacy 1, 4, 8 and 16-bit color depths behind a toggle
- Updated README

### Internal Changes

- Removed `RuntimeIdentifier` from project files, it is set at publish time

### Dependency Updates

- Bumped Microsoft.NET.Test.Sdk from 18.10.1 to 18.12.0
- Bumped NUnit from 4.6.1 to 5.0.0
- Bumped NUnit3TestAdapter from 6.3.0 to 6.4.0

## v1.1.0 - 2026-09-26

### User-Visible Changes

- Added opening of existing icons, including palettized and PNG-compressed entries
- Added opening or importing files by dropping them on the window
- Added command to add sub-images to an icon
- Added command to delete sub-images from an icon
- Added support for 1, 4, 8 and 16-bit color depths
- Changed saving to keep the color depths of an opened icon
- Changed New Icon dialog to offer every supported color depth and remember the selection per depth
- Fixed indexed icons being displayed incorrectly by non-conformant viewers
- Updated README with a user guide

### Internal Changes

- Added social media preview image to GitHub Pages website
- Added more tests

### Dependency Updates

- Bumped Microsoft.NET.Test.Sdk from 18.8.1 to 18.10.1
- Bumped Microsoft.Xaml.Behaviors.Wpf from 1.1.142 to 1.1.161
- Bumped NUnit3TestAdapter from 6.2.0 to 6.3.0

## v1.0.0 - 2026-07-17

First official release.

---

[← Back to Home](./) · [Screenshots](Screenshots) · [GitHub Repository](https://github.com/pzychotic/TinyIcon) · [Releases](https://github.com/pzychotic/TinyIcon/releases)

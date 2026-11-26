$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'build-video-compressor.ps1') -FolderEdition

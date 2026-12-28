#!/bin/sh
# Builds out/CumpassFluid.dll. Needs the .NET SDK and a game folder with BepInEx, KKAPI, Timeline and Sideloader.
#   bash build.sh "D:/Games/Koikatsu"
# The shaders are already built in unity/cumpass_fluid and get packed inside the dll.
G="$1"; [ -f "$G/CharaStudio.exe" ] || { echo "Usage: bash build.sh <Koikatsu folder>"; exit 1; }
cd "$(dirname "$0")" && mkdir -p out
M="$G/CharaStudio_Data/Managed"; P="$G/BepInEx/plugins"
CSC="$(ls -d "C:/Program Files/dotnet/sdk/"*/Roslyn/bincore/csc.dll | tail -1)"
dotnet "$CSC" -nologo -target:library -optimize+ -langversion:7.3 -nostdlib -noconfig -warn:4 -out:out/CumpassFluid.dll \
  -resource:unity/cumpass_fluid,cumpass_fluid -resource:unity/icon.png,icon \
  -r:"$M/mscorlib.dll" -r:"$M/System.dll" -r:"$M/System.Core.dll" -r:"$M/System.Xml.dll" \
  -r:"$M/UnityEngine.dll" -r:"$M/UnityEngine.UI.dll" -r:"$M/Assembly-CSharp.dll" -r:"$M/Assembly-CSharp-firstpass.dll" \
  -r:"$G/BepInEx/core/BepInEx.dll" -r:"$G/BepInEx/core/0Harmony.dll" -r:"$P/KKAPI.dll" -r:"$P/Timeline.dll" -r:"$P/KK_BepisPlugins/ExtensibleSaveFormat.dll" -r:"$P/KK_BepisPlugins/Sideloader.dll" src/*.cs

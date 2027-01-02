#!/bin/sh
# Builds the plugins. Usage: ./build.sh <folder with the reference DLLs> [plugin ...]
# Without plugin names it builds all eight. GarboEndDate and DcmHelicopters also need AnchorChain.dll. The DLLs are written to out/.
# Needs the Mono C# compiler (Debian/Ubuntu: apt install mono-mcs). See README.md for the reference DLLs.
set -e
[ -n "$1" ] || { sed -n 2,4p "$0"; exit 1; }
R=$(cd "$1" && pwd)
shift
cd "$(dirname "$0")"
[ $# -gt 0 ] || set -- TroopLanding ModernSquads StrfDismount Paradrop PolnocnyLanding GarboEndDate DcmHelicopters IlluminationRockets
L=""
for d in mscorlib System System.Core netstandard Seapower-Scripts UnityEngine UnityEngine.CoreModule UnityEngine.IMGUIModule \
  UnityEngine.InputLegacyModule UnityEngine.PhysicsModule UnityEngine.AudioModule UnityEngine.AnimationModule \
  UnityEngine.ParticleSystemModule UniRx ParadoxNotion Assets Libraries Plugins BepInEx 0Harmony Unity.Mathematics \
  UnityEngine.TextRenderingModule Noesis.NoesisGUI CommunityToolkit.Mvvm; do
  [ -f "$R/$d.dll" ] || { echo "Missing reference: $R/$d.dll"; exit 1; }
  L="$L -r:$R/$d.dll"
done
mkdir -p out
for p in "$@"; do
  X=""
  case $p in GarboEndDate|DcmHelicopters)
    for d in AnchorChain Newtonsoft.Json; do
      [ -f "$R/$d.dll" ] || { echo "Missing reference: $R/$d.dll"; exit 1; }
      X="$X -r:$R/$d.dll"
    done;;
  esac
  case $p in
    TroopLanding) n=Mi24aTroopLanding; s="Mi24aTroopLanding.cs Written.cs HoldMath.cs ../Shared/Facts.cs";;
    ModernSquads) n=ModernSquads; s="ModernSquads.cs";;
    StrfDismount) n=StrfDismount; s="StrfDismount.cs ../Shared/FoldWindow.cs";;
    Paradrop) n=Paradrop; s="Paradrop.cs Airland.cs Written.cs Capture.cs DropMath.cs ../Shared/Facts.cs ../Shared/FoldWindow.cs";;
    PolnocnyLanding) n=PolnocnyLanding; s="PolnocnyLanding.cs ../Shared/FoldWindow.cs";;
    GarboEndDate) n=CampaignEndDate; s="CampaignEndDate.cs";;
    DcmHelicopters) n=DcmHelicopters; s="DcmHelicopters.cs";;
    IlluminationRockets) n=IlluminationRockets; s="IlluminationRockets.cs ../Shared/FoldWindow.cs";;
    *) echo "Unknown plugin: $p"; exit 1;;
  esac
  ( cd $p && mcs -nostdlib -noconfig -langversion:7 -optimize+ -target:library -out:../out/$n.dll $L $X $s )
done
( cd out && sha256sum *.dll )

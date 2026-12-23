#!/bin/sh
set -e
cd "$(dirname "$0")/.."
mkdir -p Plugins/macOS
clang++ -std=c++17 -O3 -DNDEBUG -fvisibility=hidden -fno-exceptions -fno-rtti -arch x86_64 -arch arm64 \
  -mmacosx-version-min=11.0 -dynamiclib -install_name @rpath/uflex_native.dylib \
  Plugins/Source/uflex.cpp -o Plugins/macOS/uflex_native.dylib

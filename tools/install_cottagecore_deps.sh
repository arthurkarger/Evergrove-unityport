#!/usr/bin/env bash
set -euo pipefail
# Ubuntu's FBX exporter needs distro NumPy even if runner Python has pip NumPy.
packages=()
if ! command -v blender >/dev/null; then packages+=(blender); fi
if ! /usr/bin/python3 -c 'import numpy' >/dev/null 2>&1; then packages+=(python3-numpy); fi
if ! /usr/bin/python3 -c 'import cairosvg' >/dev/null 2>&1; then packages+=(python3-cairosvg); fi
if [ "${#packages[@]}" -gt 0 ]; then
  sudo apt-get -o Acquire::Retries=3 update -q
  sudo apt-get -o Acquire::Retries=3 install -y --no-install-recommends "${packages[@]}"
fi
/usr/bin/python3 -c 'import cairosvg, numpy'
blender -b --python-exit-code 1 --python-expr 'import numpy; print("Blender NumPy", numpy.__version__)'

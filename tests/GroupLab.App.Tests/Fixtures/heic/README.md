# HEIC test pictures

Two small synthetic pictures for suggestion 74's HEIC tests, made on 2026-12-11 by libheif's own encoder (`heif-enc`) on a GitHub
Ubuntu runner (the one-off `heic-fixtures` workflow, since removed). Nobody's photograph, and no metadata beyond what the encoder writes.

- `square.heic`: a 64 by 64 grey square with a dark disc in the middle, written as a monochrome HEIC, which Windows' codec does not read
  (no phone makes one; libheif reads it).
- `turned.heic`: an 80 by 40 white picture with a red band down its left side, stored with the file's own turn (270 degrees anticlockwise)
  and a crop, as an iPhone stores a photo taken upright; read upright, it is 40 by 80 with the red band along the top.

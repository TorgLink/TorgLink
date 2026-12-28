"""Generate the shared default group avatar artwork.

The SVG is the canonical vector source. The PNG master is rendered from the
same geometry and copied into both client projects as an embedded resource.
Requires Pillow; this is a developer-time utility, not a build dependency.
"""

from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter


ROOT = Path(__file__).resolve().parents[1]
SVG_PATH = ROOT / "assets" / "groups" / "default-group-avatar.svg"
PNG_PATHS = (
    ROOT / "src" / "TorgLink.Maui" / "Resources" / "Images" / "default_group_avatar.png",
    ROOT / "src" / "TorgLink.WinForms" / "Resources" / "default_group_avatar.png",
)

SIZE = 256
SUPERSAMPLE = 4
SCALE = SIZE * SUPERSAMPLE / 256.0
GREY = (128, 128, 128, 255)
WHITE = (255, 255, 255, 255)

SVG = """<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256" role="img" aria-label="Default group avatar">
  <defs>
    <clipPath id="badge-clip">
      <circle cx="128" cy="128" r="124"/>
    </clipPath>
  </defs>
  <circle cx="128" cy="128" r="124" fill="#808080"/>
  <g clip-path="url(#badge-clip)" fill="#FFFFFF">
    <circle cx="85.5" cy="86.5" r="21.5"/>
    <ellipse cx="85.5" cy="166" rx="47.5" ry="60"/>
    <circle cx="170.5" cy="86.5" r="21.5"/>
    <ellipse cx="170.5" cy="166" rx="47.5" ry="60"/>
    <g fill="#808080" stroke="#808080" stroke-width="6.5" stroke-linejoin="round">
      <circle cx="128" cy="104" r="30.5"/>
      <path d="M 111 132 C 82 137 60 158 60 188 C 60 222 88 243 128 243 C 168 243 196 222 196 188 C 196 158 174 137 145 132 Z"/>
    </g>
    <circle cx="128" cy="104" r="30.5"/>
    <path d="M 111 132 C 82 137 60 158 60 188 C 60 222 88 243 128 243 C 168 243 196 222 196 188 C 196 158 174 137 145 132 Z"/>
  </g>
</svg>
"""


def ellipse(draw: ImageDraw.ImageDraw, cx: float, cy: float, rx: float, ry: float, fill: int | tuple[int, int, int, int]) -> None:
    box = (
        round((cx - rx) * SCALE),
        round((cy - ry) * SCALE),
        round((cx + rx) * SCALE),
        round((cy + ry) * SCALE),
    )
    draw.ellipse(box, fill=fill)


def circle(draw: ImageDraw.ImageDraw, cx: float, cy: float, r: float, fill: int | tuple[int, int, int, int]) -> None:
    ellipse(draw, cx, cy, r, r, fill)


def cubic(p0: tuple[float, float], p1: tuple[float, float], p2: tuple[float, float], p3: tuple[float, float], steps: int = 24) -> list[tuple[float, float]]:
    points = []
    for i in range(steps + 1):
        t = i / steps
        u = 1 - t
        points.append((
            u ** 3 * p0[0] + 3 * u ** 2 * t * p1[0] + 3 * u * t ** 2 * p2[0] + t ** 3 * p3[0],
            u ** 3 * p0[1] + 3 * u ** 2 * t * p1[1] + 3 * u * t ** 2 * p2[1] + t ** 3 * p3[1],
        ))
    return points


def foreground_body_points() -> list[tuple[int, int]]:
    path = []
    path += cubic((111, 132), (82, 137), (60, 158), (60, 188))
    path += cubic((60, 188), (60, 222), (88, 243), (128, 243))
    path += cubic((128, 243), (168, 243), (196, 222), (196, 188))
    path += cubic((196, 188), (196, 158), (174, 137), (145, 132))
    return [(round(x * SCALE), round(y * SCALE)) for x, y in path]


def main() -> None:
    canvas = Image.new("RGBA", (round(256 * SCALE), round(256 * SCALE)), (128, 128, 128, 0))
    draw = ImageDraw.Draw(canvas)

    circle(draw, 128, 128, 124, GREY)

    # Two smaller users behind the central figure.
    for cx in (85.5, 170.5):
        circle(draw, cx, 86.5, 21.5, WHITE)
        ellipse(draw, cx, 166, 47.5, 60, WHITE)

    # A grey outline separates the foreground user from the two behind.
    foreground = Image.new("L", canvas.size, 0)
    foreground_draw = ImageDraw.Draw(foreground)
    ellipse(foreground_draw, 128, 104, 30.5, 30.5, 255)
    foreground_draw.polygon(foreground_body_points(), fill=255)
    outline = foreground.filter(ImageFilter.MaxFilter(2 * round(3.25 * SCALE) + 1))
    canvas.paste(GREY, (0, 0), outline)
    canvas.paste(WHITE, (0, 0), foreground)

    # Clip the silhouettes to the circular badge and keep transparent corners.
    mask = Image.new("L", canvas.size, 0)
    ImageDraw.Draw(mask).ellipse(
        (
            round((128 - 124) * SCALE),
            round((128 - 124) * SCALE),
            round((128 + 124) * SCALE),
            round((128 + 124) * SCALE),
        ),
        fill=255,
    )
    canvas.putalpha(ImageChops.multiply(canvas.getchannel("A"), mask))

    result = canvas.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
    SVG_PATH.parent.mkdir(parents=True, exist_ok=True)
    SVG_PATH.write_text(SVG, encoding="utf-8", newline="\n")
    for path in PNG_PATHS:
        path.parent.mkdir(parents=True, exist_ok=True)
        result.save(path, format="PNG", optimize=True)
    print(f"Wrote {SVG_PATH}")
    for path in PNG_PATHS:
        print(f"Wrote {path} ({path.stat().st_size} bytes)")


if __name__ == "__main__":
    main()

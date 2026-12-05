#!/usr/bin/env python3
"""Draw the Vastu 16-zone (or 8-direction) chakra on a floor-plan image, and/or
report which zone each named point falls in.

Coordinates are image pixels: x to the right, y downwards, origin top-left.

--north is where north points on the image, in degrees clockwise from the
image's "up": 0 = north is up, 90 = north points right, 180 = north is down,
270 = north points left, 15 = north arrow tilted 15 deg clockwise.

Examples:
  # Plan with north up, centre = image centre
  zone_overlay.py plan.png --north 0 --out plan_zones.png

  # Irregular plan: centre = centroid of the footprint polygon
  zone_overlay.py plan.png --north 12 \
      --polygon "40,30 820,30 820,400 560,400 560,700 40,700" --out zones.png

  # Classify rooms (no image needed if --center is given)
  zone_overlay.py --north 0 --center 400,350 \
      --points "Kitchen:700,600;Toilet:720,80;Master bed:90,640"

Needs Pillow only for drawing (pip install pillow).
"""
import argparse
import math
import sys

ZONES16 = ["N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE",
           "S", "SSW", "SW", "WSW", "W", "WNW", "NW", "NNW"]
ZONES8 = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"]

# Approximate element tint per direction (RGBA), for orientation only.
ELEMENT = {
    "N": "water", "NNE": "water", "NNW": "water", "NE": "water",
    "ENE": "air", "E": "air", "ESE": "air",
    "SE": "fire", "SSE": "fire", "S": "fire",
    "SSW": "earth", "SW": "earth", "WSW": "earth",
    "W": "space", "WNW": "space", "NW": "air",
}
TINT = {
    "water": (40, 110, 230, 45), "air": (60, 180, 90, 45),
    "fire": (235, 80, 40, 45), "earth": (230, 180, 30, 50),
    "space": (150, 150, 160, 40),
}


def centroid(points):
    """Area-weighted centroid of a simple polygon (shoelace formula)."""
    a = cx = cy = 0.0
    n = len(points)
    for i in range(n):
        x0, y0 = points[i]
        x1, y1 = points[(i + 1) % n]
        cross = x0 * y1 - x1 * y0
        a += cross
        cx += (x0 + x1) * cross
        cy += (y0 + y1) * cross
    a *= 0.5
    if abs(a) < 1e-9:
        raise ValueError("polygon has zero area")
    return cx / (6 * a), cy / (6 * a)


def parse_xy(s):
    x, y = s.split(",")
    return float(x), float(y)


def bearing(center, pt, north):
    """Compass bearing (0 = N, clockwise) of pt as seen from center."""
    dx, dy = pt[0] - center[0], pt[1] - center[1]
    image_angle = math.degrees(math.atan2(dx, -dy))  # clockwise from image up
    return (image_angle - north) % 360


def zone_of(b, zones):
    width = 360 / len(zones)
    return zones[int(((b + width / 2) % 360) // width)]


def draw(args, center, zones):
    try:
        from PIL import Image, ImageDraw, ImageFont
    except ImportError:
        sys.exit("Pillow is needed for drawing: pip install pillow")

    img = Image.open(args.image).convert("RGBA")
    w, h = img.size
    radius = math.hypot(max(center[0], w - center[0]),
                        max(center[1], h - center[1])) + 5
    overlay = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)
    width = 360 / len(zones)
    box = [center[0] - radius, center[1] - radius,
           center[0] + radius, center[1] + radius]

    for i, z in enumerate(zones):
        start_b = i * width - width / 2
        # PIL angles: degrees clockwise from 3 o'clock.
        s = start_b + args.north - 90
        if not args.no_tint:
            d.pieslice(box, s, s + width, fill=TINT[ELEMENT[z]])

    try:
        font = ImageFont.truetype("DejaVuSans-Bold.ttf", max(12, w // 45))
    except OSError:
        font = ImageFont.load_default()

    for i, z in enumerate(zones):
        b = i * width - width / 2
        t = math.radians(b + args.north)
        end = (center[0] + radius * math.sin(t), center[1] - radius * math.cos(t))
        d.line([center, end], fill=(200, 0, 0, 220), width=max(1, w // 400))
        # label at the middle of the zone, 38% of the way to the shorter edge
        tm = math.radians(i * width + args.north)
        r = 0.42 * min(w, h)
        lx, ly = center[0] + r * math.sin(tm), center[1] - r * math.cos(tm)
        bbox = d.textbbox((0, 0), z, font=font)
        tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
        d.rectangle([lx - tw / 2 - 4, ly - th / 2 - 4, lx + tw / 2 + 4, ly + th / 2 + 6],
                    fill=(255, 255, 255, 210))
        d.text((lx - tw / 2, ly - th / 2), z, fill=(150, 0, 0, 255), font=font)

    # Brahmasthan marker and north arrow
    rr = max(6, w // 80)
    d.ellipse([center[0] - rr, center[1] - rr, center[0] + rr, center[1] + rr],
              outline=(0, 0, 0, 255), width=3, fill=(255, 215, 0, 230))
    tn = math.radians(args.north)
    ax, ay = w - 60, 70
    tip = (ax + 45 * math.sin(tn), ay - 45 * math.cos(tn))
    tail = (ax - 30 * math.sin(tn), ay + 30 * math.cos(tn))
    d.line([tail, tip], fill=(0, 0, 0, 255), width=4)
    d.ellipse([tip[0] - 6, tip[1] - 6, tip[0] + 6, tip[1] + 6], fill=(0, 0, 0, 255))
    d.text((tip[0] + 8, tip[1] - 8), "N", fill=(0, 0, 0, 255), font=font)

    if args.polygon:
        d.line(args.polygon + [args.polygon[0]], fill=(0, 0, 255, 200),
               width=max(1, w // 300))

    for name, pt in args.points:
        d.ellipse([pt[0] - 5, pt[1] - 5, pt[0] + 5, pt[1] + 5], fill=(0, 0, 255, 255))
        d.text((pt[0] + 7, pt[1] - 7), name, fill=(0, 0, 160, 255), font=font)

    out = Image.alpha_composite(img, overlay).convert("RGB")
    out.save(args.out)
    print(f"Saved {args.out}")


def main():
    p = argparse.ArgumentParser(description=__doc__,
                                formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("image", nargs="?", help="floor plan image (png/jpg)")
    p.add_argument("--north", type=float, required=True,
                   help="direction north points on the image, degrees clockwise from up")
    p.add_argument("--center", type=parse_xy, help="x,y of the Brahmasthan")
    p.add_argument("--polygon", help='footprint corners "x1,y1 x2,y2 ..." (centre = centroid)')
    p.add_argument("--points", default="", help='"Name:x,y;Name2:x,y" to classify')
    p.add_argument("--zones", type=int, choices=[8, 16], default=16)
    p.add_argument("--no-tint", action="store_true", help="lines and labels only")
    p.add_argument("--out", help="output image path (enables drawing)")
    args = p.parse_args()

    args.polygon = [parse_xy(t) for t in args.polygon.split()] if args.polygon else None
    args.points = [(n.strip(), parse_xy(xy)) for n, xy in
                   (item.split(":", 1) for item in args.points.split(";") if item.strip())]
    zones = ZONES16 if args.zones == 16 else ZONES8

    if args.center:
        center = args.center
    elif args.polygon:
        center = centroid(args.polygon)
    elif args.image:
        from PIL import Image
        w, h = Image.open(args.image).size
        center = (w / 2, h / 2)
    else:
        sys.exit("Give --center, --polygon or an image")

    print(f"Centre (Brahmasthan): {center[0]:.0f},{center[1]:.0f}  north at {args.north:g} deg")
    for name, pt in args.points:
        b = bearing(center, pt, args.north)
        dist = math.hypot(pt[0] - center[0], pt[1] - center[1])
        print(f"  {name:<20} bearing {b:6.1f} deg  zone {zone_of(b, zones):<4} "
              f"(16-zone: {zone_of(b, ZONES16)}, 8-dir: {zone_of(b, ZONES8)})  dist {dist:.0f}px")

    if args.out:
        if not args.image:
            sys.exit("--out needs an image")
        draw(args, center, zones)


if __name__ == "__main__":
    main()

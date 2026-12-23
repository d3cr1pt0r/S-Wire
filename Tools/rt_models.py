"""Original +Z-facing RT housings. Regenerate with import_wire_models.py --rt."""
from lcd_models import block


def build(mesh):
    # All masters have a centered 20 by 20 opening. Only the window is hollow.
    for style in ('window', 'plate', 'crt', 'plasma', 'rack', 'console', 'sign', 'tray'):
        border = 0.25 if style == 'plate' else 1 if style in ('plasma', 'sign', 'tray') else 2
        span = 20 + 2 * border
        edge = 10 + border / 2
        parts = []
        if style != 'window':
            parts.append(block(0, 0, 0, span, span, 0.9))
        trim = 'silver' if style in ('window', 'crt', 'tray', 'rack') else 'graphite'
        for side in (-edge, edge):
            z = 0 if style == 'window' else 0.9
            parts.extend([block(side, 0, z, border, span, 1-z, trim),
                          block(0, side, z, 20, border, 1-z, trim)])
        if style in ('crt', 'plasma', 'rack', 'console'):
            parts.append(block(-edge, 8, 1, border*.25, 1, .01, 'amber'))
        if style in ('crt', 'console'):
            for y in range(-8, 2, 2):
                parts.append(block(-edge, y, 1, 1, 1, .01, 'graphite' if style == 'crt' else 'silver', 8))
        if style in ('rack', 'sign'):
            for side in (-edge, edge):
                for x in (-9, 9):
                    parts.append(block(x, side, 1, .5, .5, .01, 'graphite' if style == 'rack' else 'silver', 8))
        mesh(style, parts, [0, 0, 0])

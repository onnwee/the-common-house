"""Fill the black texels a bake leaves where its rays missed the detailed body.

A loose shirt can sit further from the low-poly body than the bake looks, which leaves black holes in
the clothes. Each hole takes the average colour of the nearest painted area that surrounds it.
"""

import numpy


def fill(pixels):
    """Fills a square array of size x size x channels, with colour in the first three channels."""
    colour = numpy.array(pixels[..., :3], dtype=float)
    missed = colour.max(axis=2) < 3 / 255
    # Rays part-missed at a hole's edge, so its rim is too dark as well.
    for _ in range(4):
        missed = missed | numpy.roll(missed, 1, 0) | numpy.roll(missed, -1, 0) | numpy.roll(missed, 1, 1) | numpy.roll(missed, -1, 1)
    weight = (~missed).astype(float)
    levels = []
    while len(weight) > 1:
        levels.append((colour, weight))
        half = len(weight) // 2
        grouped = (colour * weight[..., None]).reshape(half, 2, half, 2, 3).sum(axis=(1, 3))
        count = weight.reshape(half, 2, half, 2).sum(axis=(1, 3))
        colour = grouped / numpy.maximum(count, 1)[..., None]
        weight = (count > 0).astype(float)
    for finer, painted in reversed(levels):
        coarse = colour.repeat(2, axis=0).repeat(2, axis=1)
        colour = numpy.where(painted[..., None] > 0, finer, coarse)
    result = numpy.array(pixels)
    result[..., :3] = colour
    return result


def fill_image(image):
    """Fills a Blender image in place."""
    width, height = image.size
    image.pixels = fill(numpy.array(image.pixels[:]).reshape(height, width, image.channels)).ravel()

"""Close the open eyes and mouth of MPFB's proxy741 body and paint simple ones.

The proxy expects separate eyes and teeth. Without them a camera sees through the head. Each eye gets
one face with a small painted eye, and the mouth gets a dark one, on a corner of the texture that no
other face uses.
"""
import bmesh

# Texels of the finished texture, from its bottom left: x, y, width, height.
EYE = (112, 120, 12, 5)
MOUTH = (112, 113, 4, 4)
WHITE = (0.50, 0.44, 0.40)
LID = (0.20, 0.13, 0.10)
IRIS = (0.09, 0.055, 0.035)
LIPS = (0.17, 0.07, 0.065)


def open_loops(mesh):
    """Groups of joined edges that belong to only one face."""
    left = {edge for edge in mesh.edges if edge.is_boundary}
    loops = []
    while left:
        loop = [left.pop()]
        reached = set(loop[0].verts)
        grown = True
        while grown:
            joined = {edge for edge in left if reached.intersection(edge.verts)}
            grown = bool(joined)
            left -= joined
            loop.extend(joined)
            for edge in joined:
                reached.update(edge.verts)
        loops.append((loop, reached))
    return loops


def close(obj, size):
    """Fills the three holes. Returns how many eyes and mouths it found."""
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    layer = mesh.loops.layers.uv.active
    blocks = [EYE, MOUTH]
    for face in mesh.faces:
        for corner in face.loops:
            u, v = corner[layer].uv * size
            if any(x <= u <= x + width and y <= v <= y + height for x, y, width, height in blocks):
                raise ValueError("The corner kept for eyes is in use")
    found = [0, 0]
    for edges, points in open_loops(mesh):
        middle = sum(point.co.x for point in points) / len(points)
        is_mouth = abs(middle) < 0.01
        found[is_mouth] += 1
        face = bmesh.ops.contextual_create(mesh, geom=edges)["faces"][0]
        # Neighbours that face the same way run along their shared edge in opposite directions. A mouth is
        # too flat for its own normal to tell.
        ours, theirs = edges[0].link_loops
        if ours.vert == theirs.vert:
            face.normal_flip()
        face.smooth = True
        low = [min(point.co[axis] for point in points) for axis in (0, 2)]
        high = [max(point.co[axis] for point in points) for axis in (0, 2)]
        x, y, width, height = blocks[is_mouth]
        for corner in face.loops:
            across = (corner.vert.co.x - low[0]) / (high[0] - low[0])
            up = (corner.vert.co.z - low[1]) / (high[1] - low[1])
            corner[layer].uv = ((x + 0.2 + across * (width - 0.4)) / size, (y + 0.2 + up * (height - 0.4)) / size)
    mesh.to_mesh(obj.data)
    mesh.free()
    return tuple(found)


def paint(image):
    """Paints the eye and the mouth on the finished texture."""
    size = image.size[0]
    pixels = list(image.pixels)

    def dot(x, y, colour):
        start = (y * size + x) * image.channels
        pixels[start:start + 3] = colour

    x, y, width, height = EYE
    for row in range(-1, height + 1):
        for column in range(-1, width + 1):
            colour = LID if row >= height - 1 or column in (-1, width) else IRIS if 4 <= column < width - 4 else WHITE
            dot(x + column, y + row, colour)
    x, y, width, height = MOUTH
    for row in range(-1, height + 1):
        for column in range(-1, width + 1):
            dot(x + column, y + row, LIPS)
    image.pixels = pixels

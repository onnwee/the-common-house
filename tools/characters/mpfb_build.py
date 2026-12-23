"""Build one character from a recipe with MPFB inside Blender and export it for Unity.

Run through scripts/build_characters.py, which pins Blender, MPFB, and the asset packs:

    blender -b --python tools/characters/mpfb_build.py -- RECIPE.json OUTPUT_DIR

The recipe names MakeHuman assets by their path below each asset type's folder, for example
"hair": "short02/short02.mhclo". The script writes OUTPUT_DIR/<id>.fbx, and writes OUTPUT_DIR/<id>.character.json with each material's MPFB
object type and texture roles (used to build Unity materials) and the asset file each texture
came from, with the copyright holders named in its asset file (used for provenance). Textures are
copied under OUTPUT_DIR/Textures/ at their path inside the asset packs.

Five optional fields add what the asset packs do not have. "coat" and "gloves" are RGB colours: each is
cut from the base mesh's own clothing helpers or hands and let out by a couple of centimetres. "tints"
multiplies the colour of a named asset. "grey" takes the colour out of the hair and brows and lightens them by
the given factor. "faceless" smooths the features away and paints the skin one
colour, for people whom a recording did not catch.
"""
import json
import os
import shutil
import sys

import bmesh
import bpy
from mathutils import Matrix, kdtree

MPFB = "bl_ext.user_default.mpfb"
HumanService = __import__(MPFB + ".services.humanservice", fromlist=["HumanService"]).HumanService
ExportService = __import__(MPFB + ".services.exportservice", fromlist=["ExportService"]).ExportService
AssetService = __import__(MPFB + ".services.assetservice", fromlist=["AssetService"]).AssetService
LocationService = __import__(MPFB + ".services.locationservice", fromlist=["LocationService"]).LocationService
ObjectService = __import__(MPFB + ".services.objectservice", fromlist=["ObjectService"]).ObjectService

# Finger and hand bones of the game_engine rig, which gloves cover.
HAND_BONES = ("hand_", "thumb_", "index_", "middle_", "ring_", "pinky_")
BODYPARTS = ("eyes", "eyebrows", "eyelashes", "teeth", "tongue", "hair")
PHENOTYPE_KEYS = ("gender", "age", "muscle", "weight", "proportions", "height", "cupsize", "firmness")


def fail(message):
    sys.stdout.flush()
    print("CHARACTER BUILD FAILED: " + message, file=sys.stderr)
    sys.exit(1)


def resolve(reference, subdir):
    path = AssetService.find_asset_absolute_path(reference, asset_subdir=subdir)
    if not path or not os.path.isfile(path):
        fail(f"cannot find {subdir} asset '{reference}'; check the recipe and installed asset packs")
    return path


def human_info(recipe):
    info = HumanService._create_default_human_info_dict()  # pylint: disable=protected-access
    phenotype = recipe.get("phenotype", {})
    for key, value in phenotype.items():
        if key == "race":
            info["phenotype"]["race"] = dict(value)
        elif key in PHENOTYPE_KEYS:
            info["phenotype"][key] = float(value)
        else:
            fail(f"unknown phenotype key '{key}'")
    for part in BODYPARTS:
        reference = recipe.get(part, "")
        if reference:
            resolve(reference, part)
        info[part] = reference
    info["clothes"] = list(recipe.get("clothes", []))
    for reference in info["clothes"]:
        resolve(reference, "clothes")
    info["skin_mhmat"] = recipe["skin"]
    resolve(recipe["skin"], "skins")
    # Simple image-texture materials, so the FBX exporter can find and copy every texture.
    info["skin_material_type"] = "MAKESKIN"
    info["eyes_material_type"] = "MAKESKIN"
    info["clothes_material_type"] = "MAKESKIN"
    info["alternative_materials"] = {}
    info["rig"] = recipe.get("rig", "game_engine")
    return info


# These asset files name nobody; the pack's own page, which the provenance entry links, does.
AUTHORS_ON_PACK_PAGE = {"cutoff3d_indian_female_skin": "CutOff3D", "cutoff3d_indian_female_enhanced": "CutOff3D"}


def asset_authors(texture):
    """Copyright holders named in the header of the MakeHuman asset file beside a texture, or on its pack's page."""
    folder = os.path.dirname(texture)
    authors = []
    for name in sorted(os.listdir(folder)):
        if not name.endswith((".mhclo", ".mhmat")):
            continue
        with open(os.path.join(folder, name), encoding="utf-8", errors="replace") as handle:
            for line in handle:
                if not line.startswith("#"):
                    break
                text = line.lstrip("# ").strip()
                if text.lower().startswith("copyright (c)"):
                    holder = text[len("copyright (c)"):].strip()
                    holder = holder.split(",")[0].strip()
                    holder = " ".join(word for word in holder.split() if not word.isdigit())
                    if holder and holder not in authors:
                        authors.append(holder)
    if not authors and os.path.basename(folder) in AUTHORS_ON_PACK_PAGE:
        authors.append(AUTHORS_ON_PACK_PAGE[os.path.basename(folder)])
    if not authors:
        fail(f"no copyright holders found beside {texture}")
    return authors


def texture_role(node, path):
    """'normal' when the image feeds a Normal Map node, 'ao' by name, otherwise 'diffuse'."""
    for link in node.outputs[0].links:
        if link.to_node.type == "NORMAL_MAP":
            return "normal"
    name = os.path.basename(path).lower()
    if "_ao" in name:
        return "ao"
    if "_normal" in name:
        return "normal"
    return "diffuse"


def material_table(rig):
    """Per material: MPFB object type and texture paths by role, for building Unity materials."""
    table = {}
    for obj in rig.children_recursive:
        kind = (ObjectService.get_object_type(obj) or "Unknown").lower()
        for slot in getattr(obj, "material_slots", []):
            material = slot.material
            if material is None or material.name in table:
                continue
            maps = {}
            if material.use_nodes:
                for node in material.node_tree.nodes:
                    if node.type == "TEX_IMAGE" and node.image and node.image.filepath:
                        path = os.path.realpath(bpy.path.abspath(node.image.filepath))
                        maps[texture_role(node, path)] = path
            table[material.name] = {"kind": kind, "maps": maps}
    return table


def group_weights(mesh, groups, wanted):
    """Per vertex: summed weight in the vertex groups whose name passes `wanted`."""
    chosen = {index for index, name in enumerate(groups) if wanted(name)}
    return [sum(entry.weight for entry in vertex.groups if entry.group in chosen) for vertex in mesh.vertices]


def settle_shape(obj):
    """Turns the shape keys that made this body into its plain shape."""
    if obj.data.shape_keys is None:
        return
    shape = [point.co.copy() for point in obj.shape_key_add(name="settled", from_mix=True).data]
    obj.shape_key_clear()
    for vertex, position in zip(obj.data.vertices, shape):
        vertex.co = position


def garment(rig, body, name, colour, keep, let_out, tailor=None):
    """A new part made from the base mesh's vertices for which keep(index, position) holds, moved out along their
    normals by let_out(vertex index before cutting, position). `tailor` may then work on the cut mesh."""
    part = body.copy()
    part.data = body.data.copy()
    part.name = part.data.name = "Human." + name
    bpy.context.scene.collection.objects.link(part)
    part.modifiers.clear()
    settle_shape(part)
    mesh = part.data
    kept = {vertex.index for vertex in mesh.vertices if keep(vertex.index, vertex.co)}
    work = bmesh.new()
    work.from_mesh(mesh)
    origin = {vertex: vertex.index for vertex in work.verts}
    bmesh.ops.delete(work, geom=[face for face in work.faces if any(vertex.index not in kept for vertex in face.verts)], context="FACES")
    bmesh.ops.delete(work, geom=[vertex for vertex in work.verts if not vertex.link_faces], context="VERTS")
    if not work.faces:
        fail(f"{name}: no faces were kept")
    bmesh.ops.recalc_face_normals(work, faces=work.faces)
    work.normal_update()
    for vertex in work.verts:
        vertex.co += vertex.normal * let_out(origin[vertex], vertex.co)
    if tailor:
        tailor(work)
    work.to_mesh(mesh)
    work.free()
    material = bpy.data.materials.new("Human." + name)
    material.diffuse_color = (*colour, 1.0)
    mesh.materials.clear()
    mesh.materials.append(material)
    for polygon in mesh.polygons:
        polygon.material_index = 0
        polygon.use_smooth = True
    part.parent = rig
    part.modifiers.new("Armature", "ARMATURE").object = rig
    return material.name


def coat(rig, body, colour):
    """A straight wool coat to below the knee, from the clothing helpers MakeHuman's base mesh carries."""
    groups = [group.name for group in body.vertex_groups]
    data = body.data
    skirt = group_weights(data, groups, lambda name: name == "helper-skirt")
    tights = group_weights(data, groups, lambda name: name == "helper-tights")
    # Knee and hip heights from the rig itself, in the body's own space.
    inverse = body.matrix_world.inverted() @ rig.matrix_world
    knee = (inverse @ rig.data.bones["calf_l"].head_local).z
    hip = (inverse @ rig.data.bones["thigh_l"].head_local).z
    neck = (inverse @ rig.data.bones["neck_01"].head_local).z
    throat = (inverse @ rig.data.bones["neck_01"].head_local).xy
    hem = knee - 0.12 * (hip - knee)
    # Tights end inside the coat, a little below the top of the skirt.
    lap = hip + 0.05 * (hip - knee)
    arms = group_weights(data, groups, lambda name: name.startswith(("upperarm", "lowerarm", "hand")))

    def tailor(work):
        """A thickness at every edge, a flap down the front, a turned collar, and buttons."""
        work.normal_update()
        edges = [edge for edge in work.edges if edge.is_boundary]
        rim = {vertex: vertex.normal.copy() for edge in edges for vertex in edge.verts}
        made = [item for item in bmesh.ops.extrude_edge_only(work, edges=edges)["geom"] if isinstance(item, bmesh.types.BMVert)]
        tree = kdtree.KDTree(len(rim))
        places = list(rim)
        for index, vertex in enumerate(places):
            tree.insert(vertex.co, index)
        tree.balance()
        for vertex in made:
            vertex.co -= rim[places[tree.find(vertex.co)[1]]] * 0.02

        def doubled(faces, out):
            copy = bmesh.ops.duplicate(work, geom=list(faces))["geom"]
            work.normal_update()
            for vertex in [item for item in copy if isinstance(item, bmesh.types.BMVert)]:
                vertex.co += vertex.normal * out
        front = [face for face in work.faces if face.normal.y < -0.35 and abs(face.normal.z) < 0.8
                 and all(-0.012 < vertex.co.x < 0.085 for vertex in face.verts) and face.calc_center_median().z < neck + 0.02]
        doubled(front, 0.006)
        doubled([face for face in work.faces if face.calc_center_median().z > neck - 0.005
                 and (face.calc_center_median().xy - throat).length < 0.10], 0.012)
        for step in range(5):
            height = neck - 0.10 - step * 0.115
            near = [vertex for vertex in work.verts if vertex.normal.y < -0.5 and 0.02 < vertex.co.x < 0.09]
            anchor = min(near, key=lambda vertex: abs(vertex.co.z - height) + abs(vertex.co.x - 0.045))
            button = bmesh.ops.create_cone(work, cap_ends=True, segments=8, radius1=0.013, radius2=0.013, depth=0.006,
                                           matrix=Matrix.Translation(anchor.co + anchor.normal * 0.005) @ anchor.normal.to_track_quat("Z", "Y").to_matrix().to_4x4())
            weights = work.verts.layers.deform.verify()
            for vertex in button["verts"]:
                for group, weight in anchor[weights].items():
                    vertex[weights][group] = weight

    return garment(rig, body, "coat", colour,
                   lambda index, at: skirt[index] > 0.5 and at.z > hem or tights[index] > 0.5 and at.z > lap,
                   lambda index, at: 0.034 - 0.014 * min(1.0, arms[index]), tailor)


def gloves(rig, body, colour):
    groups = [group.name for group in body.vertex_groups]
    hands = group_weights(body.data, groups, lambda name: name.startswith(HAND_BONES))
    skin = group_weights(body.data, groups, lambda name: name == "body")
    return garment(rig, body, "gloves", colour, lambda index, at: hands[index] > 0.5 and skin[index] > 0.5, lambda index, at: 0.0035)


def smooth_face(rig, body):
    """Wears the features down until there is a head and no face."""
    head = body.vertex_groups.new(name="worn-down")
    index = body.vertex_groups["head"].index
    for vertex in body.data.vertices:
        weight = sum(entry.weight for entry in vertex.groups if entry.group == index)
        if weight > 0.3:
            head.add([vertex.index], min(1.0, weight), "REPLACE")
    settle_shape(body)
    modifier = body.modifiers.new("Worn down", "SMOOTH")
    modifier.factor = 0.5
    modifier.iterations = 90
    modifier.vertex_group = head.name
    # Before the armature, and applied by the exporter with the rest.
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.modifier_move_to_index(modifier=modifier.name, index=0)
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    body.vertex_groups.remove(body.vertex_groups["worn-down"])


def bare_under_coat(rig, body):
    """Removes the clothes a coat hides, which would come through it when an arm bends."""
    knee = rig.data.bones["calf_l"].head_local.z
    for obj in rig.children_recursive:
        if obj.type != "MESH" or ObjectService.get_object_type(obj) != "Clothes" or "shoes" in obj.name:
            continue
        settle_shape(obj)
        work = bmesh.new()
        work.from_mesh(obj.data)
        bmesh.ops.delete(work, geom=[face for face in work.faces if face.calc_center_median().z > knee + 0.03], context="FACES")
        work.to_mesh(obj.data)
        work.free()


def greyed(path, target, factor):
    """Writes a colourless, lighter copy of a texture, keeping its alpha."""
    import numpy
    image = bpy.data.images.load(path)
    pixels = numpy.array(image.pixels[:], dtype=numpy.float32).reshape(-1, 4)
    light = pixels[:, :3] @ numpy.array([0.3, 0.59, 0.11], dtype=numpy.float32)
    pixels[:, :3] = numpy.clip(light * factor, 0.0, 0.92)[:, None] * numpy.array([1.0, 0.99, 0.965], dtype=numpy.float32)
    image.pixels = pixels.ravel()
    image.filepath_raw = target
    image.file_format = "PNG"
    image.save()


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    if len(args) != 2:
        fail("expected RECIPE.json OUTPUT_DIR")
    recipe_path, output = args
    with open(recipe_path, encoding="utf-8") as handle:
        recipe = json.load(handle)
    character = recipe["id"]
    recipe.pop("note", None)
    faceless = recipe.get("faceless")
    if faceless:
        for part in ("eyes", "eyebrows", "eyelashes", "teeth", "tongue"):
            recipe.pop(part, None)
    os.makedirs(output, exist_ok=True)

    # Start from an empty scene. Factory settings would also unload the MPFB extension.
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    settings = HumanService.get_default_deserialization_settings()
    settings["subdiv_levels"] = 0
    settings["material_instances"] = "NEVER"
    basemesh = HumanService.deserialize_from_dict(human_info(recipe), settings)
    if basemesh is None:
        fail("MPFB did not create a human")

    # The copy's root is the rig; its body mesh is one of the children.
    rig = ExportService.create_character_copy(basemesh)
    if rig is None or rig.type != "ARMATURE":
        fail("the exported character has no armature")
    body = ObjectService.find_object_of_type_amongst_nearest_relatives(rig, "Basemesh")
    if body is None:
        fail("cannot find the copied body mesh")
    made = {}
    if "coat" in recipe:
        made[coat(rig, body, recipe["coat"])] = recipe["coat"]
        bare_under_coat(rig, body)
    if "gloves" in recipe:
        made[gloves(rig, body, recipe["gloves"])] = recipe["gloves"]
    # Remove helper geometry and the body faces hidden under clothes, which would otherwise
    # poke through in a game engine.
    ExportService.bake_modifiers_remove_helpers(body, bake_masks=True, bake_subdiv=False, remove_helpers=True, also_proxy=True)
    if faceless:
        smooth_face(rig, body)
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    for child in rig.children_recursive:
        if child.type == "MESH":
            child.select_set(True)
    rig.name = character
    bpy.context.view_layer.objects.active = rig

    fbx = os.path.join(output, character + ".fbx")
    # Textures are copied below rather than by the exporter, which only copies colour maps.
    bpy.ops.export_scene.fbx(
        filepath=fbx, use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
        use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False, use_armature_deform_only=True,
        bake_anim=False, path_mode="STRIP", embed_textures=False)

    user_data = os.path.realpath(LocationService.get_user_data())
    textures_dir = os.path.join(output, "Textures")
    os.makedirs(textures_dir, exist_ok=True)
    sources = {}
    materials = {}
    for material, entry in sorted(material_table(rig).items()):
        maps = {}
        if faceless and entry["kind"] == "basemesh" and material not in made:
            materials[material] = {"name": material, "kind": "basemesh", "tint": faceless}
            continue
        for role, path in entry["maps"].items():
            if not os.path.isfile(path):
                fail(f"texture {path} does not exist")
            if not path.startswith(user_data + os.sep):
                fail(f"texture {path} is outside the installed MakeHuman asset packs")
            # Keep the asset-pack layout, so characters share one copy of each texture.
            relative = os.path.relpath(path, user_data).replace(os.sep, "/")
            if relative not in sources:
                target = os.path.join(textures_dir, relative)
                os.makedirs(os.path.dirname(target), exist_ok=True)
                shutil.copyfile(path, target)
                sources[relative] = asset_authors(path)
            if "grey" in recipe and role == "diffuse" and entry["kind"] in ("hair", "eyebrows"):
                relative = relative[:-len(".png")] + "-grey.png"
                if relative not in sources:
                    greyed(path, os.path.join(textures_dir, relative), recipe["grey"])
                    sources[relative] = asset_authors(path)
            maps[role] = relative
        materials[material] = {"name": material, "kind": "cloth" if material in made else entry["kind"], **maps}
        tint = made.get(material) or next((colour for asset, colour in recipe.get("tints", {}).items() if asset in material), None)
        if tint:
            materials[material]["tint"] = tint
    # Lists rather than maps, so Unity's JsonUtility can read the file.
    description = {
        "id": character,
        "recipe": os.path.basename(recipe_path),
        "materials": [materials[name] for name in sorted(materials)],
        "textures": [{"path": path, "authors": sources[path]} for path in sorted(sources)],
    }
    with open(os.path.join(output, character + ".character.json"), "w", encoding="utf-8") as handle:
        json.dump(description, handle, indent=2, sort_keys=True)
        handle.write("\n")
    textures = sources
    print(f"CHARACTER BUILT: {character} -> {fbx} ({len(textures)} textures)")


if __name__ == "__main__":
    main()

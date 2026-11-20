"""Shared Justicar palette: warm limestone, royal blue, gold and sunlight."""
import bpy


COLORS = {
    'Limestone': (.60, .54, .44),
    'Limestone Shade': (.49, .44, .36),
    'Limestone Edge': (.75, .68, .55),
    'Mortar': (.22, .205, .18),
    'Oak': (.25, .12, .045),
    'Iron': (.16, .18, .21),
    'Royal Blue': (.035, .14, .61),
    'Gold': (.95, .58, .095),
    'Gold Highlight': (1, .79, .30),
    'Amber Glass': (1, .48, .055),
    'Sun Crystal': (1, .62, .015),
    'Sun Crystal Highlight': (1, .83, .16),
}


def create_palette():
    """Return named Blender materials used by the two Justicar generators.

    Existing named materials are reused so rerunning a generator in the same
    Blender session does not create .001 duplicates. Only amber glass and
    sunlight materials emit; this function never adds Light objects. Unity
    maps these names to shared URP materials when rebuilding the art prefab.
    """
    result = {}
    for name, color in COLORS.items():
        full_name = 'Justicar ' + name
        material = bpy.data.materials.get(full_name) or bpy.data.materials.new(full_name)
        material.diffuse_color = (*color, 1)
        material.use_nodes = True
        shader = material.node_tree.nodes['Principled BSDF']
        shader.inputs['Base Color'].default_value = (*color, 1)
        shader.inputs['Roughness'].default_value = .42 if 'Gold' in name else .8
        shader.inputs['Metallic'].default_value = .35 if 'Gold' in name else 0
        strength = .8 if name.startswith('Sun Crystal') else 1.6 if name == 'Amber Glass' else 0
        shader.inputs['Emission Color'].default_value = (*color, 1)
        shader.inputs['Emission Strength'].default_value = strength
        result[name] = material
    return result

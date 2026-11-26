"""Export the CURRENT saved Blender model, without regenerating or recoloring it.

blender --background --python Tools/Blender/export_model_for_unity.py -- \
  --source <model.blend> --output <model.fbx> [--batch-helper <export.py>] \
  [--prefix Sunspire] [--separate "Faceted sunlight crystal;Lower orbit;Upper orbit;Crown orbit"]

The adjacent .fbx.materials.json carries Principled material values to Unity.
The .blend file is never saved or modified by this exporter.
Use --materials-only after a custom/split FBX export to sync colors without
changing weapon pivots, object names, or the mesh partitioning.
"""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import bpy


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--source', required=True)
    parser.add_argument('--output', required=True)
    parser.add_argument('--batch-helper')
    parser.add_argument('--prefix', default='Model')
    parser.add_argument('--separate', default='')
    parser.add_argument('--materials-only', action='store_true')
    parser.add_argument('--solid-panels', default=None, help='Semicolon-separated -Y-facing banner parts; reuses previous export settings if omitted')
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
    source, output = Path(args.source).resolve(), Path(args.output).resolve()
    if args.solid_panels is None:
        previous = Path(str(output) + '.materials.json')
        saved = json.loads(previous.read_text(encoding='utf-8')) if previous.exists() else {}
        args.solid_panels = ';'.join(saved.get('solidPanels', []))
    bpy.ops.wm.open_mainfile(filepath=str(source))
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH' and not o.hide_render]
    if not meshes:
        raise RuntimeError('No renderable mesh objects in ' + str(source))
    # Work only in memory. Thin Blender banners often have reversed winding and
    # rely on Blender's two-sided display; explicit outward faces survive FBX.
    for name in ([] if args.materials_only else filter(None, args.solid_panels.split(';'))):
        panel = bpy.context.scene.objects.get(name)
        if panel is None or panel.type != 'MESH':
            raise RuntimeError('Missing banner mesh: ' + name)
        panel.data = panel.data.copy()
        panel.data.update()
        if sum(p.normal.y * p.area for p in panel.data.polygons) > 0:
            for polygon in panel.data.polygons:
                polygon.flip()
            panel.data.update()
        bpy.ops.object.select_all(action='DESELECT')
        panel.hide_set(False)
        panel.select_set(True)
        bpy.context.view_layer.objects.active = panel
        modifier = panel.modifiers.new('Export banner thickness', 'SOLIDIFY')
        modifier.thickness = .001
        modifier.offset = -1
        modifier.use_even_offset = True
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        print('EXPORT_SAFE_BANNER:', name, '1mm thickness; outward front normals')
    materials = {m.name: m for o in meshes for m in o.data.materials if m is not None}
    entries = []
    for name, material in sorted(materials.items()):
        principled = next((n for n in material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if material.use_nodes else None
        if principled is None:
            raise RuntimeError('Expected a Principled material: ' + name)
        for key in ('Base Color', 'Metallic', 'Roughness', 'Emission Color', 'Emission Strength', 'Alpha'):
            if principled.inputs[key].is_linked:
                raise RuntimeError('Material needs texture baking before this export: ' + name + ' / ' + key)
        strength = principled.inputs['Emission Strength'].default_value
        emission = principled.inputs['Emission Color'].default_value
        entries.append({
            'name': name,
            'baseColorLinear': list(principled.inputs['Base Color'].default_value),
            'metallic': principled.inputs['Metallic'].default_value,
            'roughness': principled.inputs['Roughness'].default_value,
            'alpha': principled.inputs['Alpha'].default_value,
            'emissionLinear': [emission[i] * strength for i in range(3)] + [1],
            'doubleSided': not material.use_backface_culling,
        })
    output.parent.mkdir(parents=True, exist_ok=True)
    if args.materials_only:
        if not output.exists():
            raise RuntimeError('Export the FBX first: ' + str(output))
        triangles = None
    elif args.batch_helper:
        spec = importlib.util.spec_from_file_location('unity_mesh_export', Path(args.batch_helper).resolve())
        helper = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(helper)
        # Keep the established mesh names, including independently animated parts.
        names = {o.name for o in meshes}
        separate = tuple(name for name in args.separate.split(';') if name in names)
        triangles = helper.export_batched(materials, output, args.prefix, separate=separate, visible_only=True)
    else:
        bpy.ops.object.select_all(action='DESELECT')
        for obj in meshes:
            obj.hide_set(False)
            obj.select_set(True)
        bpy.context.view_layer.objects.active = meshes[0]
        bpy.ops.export_scene.fbx(filepath=str(output), use_selection=True, object_types={'MESH'},
                                 axis_forward='-Z', axis_up='Y', bake_anim=False,
                                 use_mesh_modifiers=True, add_leaf_bones=False)
        triangles = sum(len(o.data.loop_triangles) for o in meshes)
    project = next((p for p in source.parents if (p / 'ProjectSettings').is_dir()), None)
    manifest = {
        'schemaVersion': 1,
        'sourceBlend': source.relative_to(project).as_posix() if project else source.name,
        'sourceSha256': hashlib.sha256(source.read_bytes()).hexdigest(),
        'modelSha256': hashlib.sha256(output.read_bytes()).hexdigest(),
        'solidPanels': [name for name in args.solid_panels.split(';') if name],
        'materials': entries,
    }
    Path(str(output) + '.materials.json').write_text(json.dumps(manifest, indent=2) + '\n', encoding='utf-8')
    print(f'BLENDER_UNITY_MATERIALS_OK: {output}; {len(entries)} authored materials' if args.materials_only else
          f'BLENDER_UNITY_EXPORT_OK: {output}; {triangles} triangles; {len(entries)} authored materials')


if __name__ == '__main__':
    main()

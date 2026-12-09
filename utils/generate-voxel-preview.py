#!/usr/bin/env python3
"""Generate a terrain voxel's inventory icon from its source textures."""

import argparse
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw


def generate_preview(albedo_path: Path, normal_path: Path, flip_green: bool = False) -> Image.Image:
    scale = 4
    size = 160 * scale
    points = [(74, 8), (149, 75), (76, 138), (3, 74), (62, 100)]
    faces = [(0, 3, 4), (0, 1, 4), (3, 2, 4), (1, 2, 4)]
    uv_triangles = [
        [(0.5, .935), (0, .135), (1, .135)],
        [(0.5, .935), (1, .135), (0, .135)],
        [(1, .135), (0.5, .935), (0, .135)],
        [(0, .135), (0.5, .935), (1, .135)],
    ]
    face_normals = [(-1, 1, -1), (1, 1, -1), (-1, -1, -1), (1, -1, -1)]
    face_tangents = [(1, 0, -1), (1, 0, 1), (-1, 0, 1), (-1, 0, -1)]

    # Camera and light are calibrated against the OreVoxels preview icons.
    rotation = np.array([[.9878, -.0309, .1525],
                         [-.0267, .9319, .3618],
                         [-.1533, -.3615, .9197]])
    light = np.array([.2145, .4855, .6027])
    light /= np.linalg.norm(light)

    def camera(vector: np.ndarray) -> np.ndarray:
        result = rotation @ vector
        result[2] *= -1
        return result / np.linalg.norm(result)

    with Image.open(albedo_path) as albedo, Image.open(normal_path) as normal:
        if normal.mode not in ("RGB", "RGBA"):
            raise ValueError(f"Normal map must have RGB channels: {normal_path}")
        source_image = albedo.convert("RGB")
        normal_image = normal.convert("RGB")
        source_image.thumbnail((512, 512), Image.Resampling.LANCZOS)
        normal_image.thumbnail((512, 512), Image.Resampling.LANCZOS)
        output = np.zeros((size, size, 3), dtype=np.uint8)
        for face, face_uv, face_normal, face_tangent in zip(
                faces, uv_triangles, face_normals, face_tangents):
            screen = np.array([[points[i][0] * scale, points[i][1] * scale, 1] for i in face])
            uv = np.array([[u, 1 - v] for u, v in face_uv])
            affine = np.linalg.solve(screen, uv)

            def project(image: Image.Image) -> Image.Image:
                w, h = image.size
                a = affine[:, 0] * w
                b = affine[:, 1] * h
                return image.transform(
                    (size, size), Image.Transform.AFFINE,
                    (a[0], a[1], a[2], b[0], b[1], b[2]),
                    Image.Resampling.BICUBIC,
                )

            colors = np.asarray(project(source_image), dtype=np.float32) / 255
            normals = np.asarray(project(normal_image), dtype=np.float32) / 127.5 - 1
            if flip_green:
                normals[:, :, 1] *= -1
            normals /= np.maximum(np.linalg.norm(normals, axis=2, keepdims=True), 1e-6)

            n = np.asarray(face_normal, dtype=float)
            n /= np.linalg.norm(n)
            tangent = np.asarray(face_tangent, dtype=float)
            tangent /= np.linalg.norm(tangent)
            bitangent = -np.cross(n, tangent)
            n, tangent, bitangent = camera(n), camera(tangent), camera(bitangent)
            diffuse = np.maximum(0, normals[:, :, 0] * np.dot(tangent, light)
                                 + normals[:, :, 1] * np.dot(bitangent, light)
                                 + normals[:, :, 2] * np.dot(n, light))
            factor = .3243 + .803098867 * diffuse
            linear = np.where(colors <= .04045, colors / 12.92, ((colors + .055) / 1.055) ** 2.4)
            linear = np.clip(linear * factor[:, :, None], 0, 1)
            srgb = np.where(linear <= .0031308, linear * 12.92, 1.055 * linear ** (1 / 2.4) - .055)
            mask = Image.new("1", (size, size))
            ImageDraw.Draw(mask).polygon(
                [(points[i][0] * scale, points[i][1] * scale) for i in face], fill=1)
            face_pixels = np.asarray(mask, dtype=bool)
            output[face_pixels] = np.uint8(np.clip(srgb[face_pixels] * 255 + .5, 0, 255))

    image = Image.fromarray(output, "RGB").convert("RGBA")
    alpha = Image.new("L", (size, size))
    ImageDraw.Draw(alpha).polygon([(x * scale, y * scale) for x, y in points[:4]], fill=244)
    image.putalpha(alpha)
    return image.resize((160, 160), Image.Resampling.LANCZOS)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--albedo", required=True, type=Path, help="Source albedo texture")
    parser.add_argument("--normal", required=True, type=Path, help="RGB tangent-space normal map")
    parser.add_argument("--output", required=True, type=Path, help="Output PNG icon")
    parser.add_argument("--flip-green", action="store_true", help="Invert the normal map's green channel")
    parser.add_argument("--force", action="store_true", help="Replace an existing output file")
    args = parser.parse_args()

    if args.output.suffix.lower() != ".png":
        parser.error("output must be a PNG file")
    if args.output.resolve() in (args.albedo.resolve(), args.normal.resolve()):
        parser.error("output must not overwrite an input texture")
    try:
        image = generate_preview(args.albedo, args.normal, args.flip_green)
        args.output.parent.mkdir(parents=True, exist_ok=True)
        with args.output.open("wb" if args.force else "xb") as output:
            image.save(output, format="PNG", optimize=True)
    except (OSError, ValueError) as error:
        parser.error(str(error))
    print(f"Generated {args.output}")


if __name__ == "__main__":
    main()

# GPU Marine Graphics Demo

Unity URP technical demo focused on advanced graphics pipeline stages: adaptive ocean tessellation, displacement, procedural geometry and GPU-driven creature movement.

## Overview

This project builds a real-time marine scene in Unity. The ocean is tessellated and displaced on the GPU, while seagulls and fish are generated procedurally from points using geometry shaders.

The demo also includes compute-shader movement: seagulls use boids-style rules on the GPU and fish sample the same wave logic as the ocean to stay naturally below the animated surface.

## Features

- URP ocean shader with adaptive tessellation, animated displacement, Fresnel, specular lighting and shoreline foam.
- Runtime wireframe visualization for inspecting tessellation density.
- Procedural seagulls and fish generated from point primitives through geometry shaders.
- Per-instance animation variation for wings and tails.
- Compute-shader movement with double buffering.
- Free camera controller for exploring the scene.

## Screenshots

### General View

![General marine scene](Documentation/Images/VistaGeneral.jpg)

### Details

![Adaptive tessellation detail](Documentation/Images/DynamicTesselationDetail.jpg)

![Seagulls generated with geometry shaders](Documentation/Images/SeagullsDetail.jpg)

![Fish generated with geometry shaders](Documentation/Images/FishDetail.jpg)

## Tech Stack

- Unity
- Universal Render Pipeline
- C#
- HLSL
- Geometry shaders
- Tessellation shaders
- Compute shaders

## Context

Academic computer graphics project developed at Universidad Rey Juan Carlos in 2026.

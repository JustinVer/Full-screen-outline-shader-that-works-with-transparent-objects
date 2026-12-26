# Full screen outline shader that works with transparent objects

Full screen outline shader that works with transparent objects. This repo contains the actual files in the "Full screen outline with transparents" folder as well as a unity package to import the files to a project.

To set up the render pass you must add the "Fullscreen Outline URP Render Feature" to your Renderer Data object, for a typical PC unity project this file would be found under Assets/Settings/PC\_Renderer, click Add Renderer Feature, then add the "TransparentFX" layer to the OutlinedLayers and the 5 materials as named, a screenshot of the added feature is also included in the repo to help with set up.


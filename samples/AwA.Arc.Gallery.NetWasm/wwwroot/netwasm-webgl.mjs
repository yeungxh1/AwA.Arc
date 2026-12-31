// 直接复用 AwAUI.Rhi.WebGL 原始 WebGL2 命令流解释器（由 .csproj 从 $(AwAUIRoot) 暂存到中间目录）。
export * from './awaui-webgl.js';
import { create as createWebGL } from './awaui-webgl.js';

// Let the browser reject a severely degraded WebGL implementation before
// binding the canvas. AwAUI can then render directly to its 2D framebuffer.
export function create(...args) {
    const forceWebGL = new URLSearchParams(location.search).get('renderer') === 'webgl';
    return createWebGL(...args, !forceWebGL);
}

-- Builds an 8-frame Tiny Swords Warrior Dash sprite sheet from the real Warrior frames + Dust_01/Dust_02 FX.
-- Output: 1536x192 horizontal sheet (8 frames of 192x192), foot pivot at (96, 132) from top = Unity (0.5, 0.3125).
-- Usage:
--   Aseprite -b --script-param src=<ascii dir with Warrior_Idle, Warrior_Run, Dust_01, Dust_02>
--               --script-param out=<ascii output dir>
--               --script build_dash.lua

local SRC = app.params.src
local OUT = app.params.out
local S = 192
local N = 8
local FOOT_X = 96
local FOOT_Y = 132

local pc = app.pixelColor
local function C(r, g, b, a) return pc.rgba(r, g, b, a or 255) end

-- Palette tokens drawn directly from Warrior_Idle / Warrior_Run
local OUTLINE   = C(22, 28, 46, 255)
local BLUE_D    = C(72, 88, 132, 255)
local BLUE_L    = C(70, 151, 172, 255)
local GOLD_D    = C(200, 168, 118, 255)
local GOLD_L    = C(239, 225, 171, 255)
local MINT_L    = C(212, 237, 194, 255)
local WHITE     = C(255, 255, 255, 255)

-- Load source sheets
local idleSheet = Image{ fromFile = SRC .. "/Warrior_Idle.png" }
local runSheet  = Image{ fromFile = SRC .. "/Warrior_Run.png" }
local dust1     = Image{ fromFile = SRC .. "/Dust_01.png" }
local dust2     = Image{ fromFile = SRC .. "/Dust_02.png" }

local function grabCell(sheet, idx, cellW, cellH, solidOnly)
  local im = Image(cellW, cellH, ColorMode.RGB)
  im:clear(0)
  for y = 0, cellH - 1 do
    for x = 0, cellW - 1 do
      local p = sheet:getPixel(idx * cellW + x, y)
      local a = pc.rgbaA(p)
      if solidOnly then
        if a == 255 then im:drawPixel(x, y, p) end
      else
        if a > 0 then im:drawPixel(x, y, p) end
      end
    end
  end
  return im
end

local function solidBottomY(im)
  local maxY = 0
  for y = 0, im.height - 1 do
    for x = 0, im.width - 1 do
      if pc.rgbaA(im:getPixel(x, y)) == 255 and y > maxY then maxY = y end
    end
  end
  return maxY
end

-- Alpha-over blend onto destination image (integer coords)
local function putBlend(dst, x, y, col)
  if x < 0 or y < 0 or x >= dst.width or y >= dst.height then return end
  local sa = pc.rgbaA(col)
  if sa == 0 then return end
  if sa == 255 then dst:drawPixel(x, y, col); return end
  local dp = dst:getPixel(x, y)
  local da = pc.rgbaA(dp)
  if da == 0 then dst:drawPixel(x, y, col); return end
  local sA = sa / 255.0
  local dA = da / 255.0
  local outA = sA + dA * (1.0 - sA)
  local r = math.floor((pc.rgbaR(col) * sA + pc.rgbaR(dp) * dA * (1.0 - sA)) / outA + 0.5)
  local g = math.floor((pc.rgbaG(col) * sA + pc.rgbaG(dp) * dA * (1.0 - sA)) / outA + 0.5)
  local b = math.floor((pc.rgbaB(col) * sA + pc.rgbaB(dp) * dA * (1.0 - sA)) / outA + 0.5)
  local a = math.floor(outA * 255 + 0.5)
  dst:drawPixel(x, y, C(r, g, b, a))
end

local function blitAlpha(dst, src, ox, oy, alphaMul)
  alphaMul = alphaMul or 1.0
  for y = 0, src.height - 1 do
    for x = 0, src.width - 1 do
      local p = src:getPixel(x, y)
      local a = pc.rgbaA(p)
      if a > 0 then
        local na = math.floor(a * alphaMul + 0.5)
        if na > 0 then
          putBlend(dst, x + ox, y + oy, C(pc.rgbaR(p), pc.rgbaG(p), pc.rgbaB(p), na))
        end
      end
    end
  end
end

-- Nearest-neighbor inverse-mapped transform anchored at source foot (anchorX, anchorY)
-- Positive shear leans the TOP of the character forward (to the right).
local function transformBody(src, sx, sy, shear, dx, dy, anchorY)
  local out = Image(S, S, ColorMode.RGB)
  out:clear(0)
  for y = 0, S - 1 do
    local relY = y - (FOOT_Y + dy)
    local srcYf = anchorY + relY / sy
    local srcY = math.floor(srcYf + 0.5)
    if srcY >= 0 and srcY < S then
      -- At head (negative relY), lean forward (+x) when shear > 0
      local lean = -shear * relY
      for x = 0, S - 1 do
        local relX = x - (FOOT_X + dx) - lean
        local srcX = math.floor(FOOT_X + relX / sx + 0.5)
        if srcX >= 0 and srcX < S then
          local p = src:getPixel(srcX, srcY)
          if pc.rgbaA(p) == 255 then
            out:drawPixel(x, y, p)
          end
        end
      end
    end
  end
  return out
end

-- Recolor a solid body image into a crisp cool cyan/ice-white afterimage ghost (pops cleanly on green grass)
local function makeGhost(body, alphaBase, brightTint)
  local g = Image(S, S, ColorMode.RGB)
  g:clear(0)
  for y = 0, S - 1 do
    for x = 0, S - 1 do
      local p = body:getPixel(x, y)
      if pc.rgbaA(p) == 255 then
        local r, gr, b = pc.rgbaR(p), pc.rgbaG(p), pc.rgbaB(p)
        local lum = (r * 0.3 + gr * 0.59 + b * 0.11) / 255.0
        local col
        if p == OUTLINE then
          col = C(36, 78, 122, math.floor(alphaBase * 0.85))
        elseif brightTint or lum > 0.65 then
          col = C(222, 246, 255, math.floor(alphaBase * 0.95))
        else
          col = C(78, 178, 214, math.floor(alphaBase * 0.90))
        end
        g:drawPixel(x, y, col)
      end
    end
  end
  return g
end

-- Draws a clean elliptical ground shadow matching the original Warrior shadow tone
local function drawShadow(dst, cx, cy, rx, ry, alpha)
  alpha = alpha or 68
  local col = C(18, 24, 38, alpha)
  for y = math.floor(cy - ry), math.ceil(cy + ry) do
    for x = math.floor(cx - rx), math.ceil(cx + rx) do
      local nx = (x - cx) / rx
      local ny = (y - cy) / ry
      if nx * nx + ny * ny <= 1.0 then
        putBlend(dst, x, y, col)
      end
    end
  end
end

-- Draws crisp tapered horizontal dash speed streaks (ice-white / sky-blue pixel art lines)
local function drawStreak(dst, x0, y, len, thick, col)
  local r, g, b, baseA = pc.rgbaR(col), pc.rgbaG(col), pc.rgbaB(col), pc.rgbaA(col)
  for t = 0, thick - 1 do
    for x = x0, x0 + len - 1 do
      local prog = (x - x0) / math.max(1, len - 1) -- 0 tail -> 1 head
      if (t == 0 or t == thick - 1) and thick >= 2 and prog < 0.25 then
        -- taper tail
      elseif prog > 0.92 and thick >= 2 and t == thick - 1 then
        -- sharp tip
      else
        local a = math.floor(baseA * (0.28 + 0.72 * prog) + 0.5)
        putBlend(dst, x, y + t, C(r, g, b, a))
      end
    end
  end
end

-- Draws a tiny crisp dust puff centered on (cx, cy) scaled cleanly from Dust_01/Dust_02
local function drawDust(dst, dustSheet, idx, cx, cy, scale, alphaMul)
  local d = grabCell(dustSheet, idx, 64, 64, false)
  local dw = math.floor(64 * scale + 0.5)
  local dh = math.floor(64 * scale + 0.5)
  local ox = math.floor(cx - dw / 2 + 0.5)
  local oy = math.floor(cy - dh / 2 + 0.5)
  for y = 0, dh - 1 do
    local sy = math.floor(y / scale)
    if sy >= 0 and sy < 64 then
      for x = 0, dw - 1 do
        local sx = math.floor(x / scale)
        if sx >= 0 and sx < 64 then
          local p = d:getPixel(sx, sy)
          local a = pc.rgbaA(p)
          if a > 0 then
            local na = math.floor(a * (alphaMul or 1.0) + 0.5)
            putBlend(dst, ox + x, oy + y, C(pc.rgbaR(p), pc.rgbaG(p), pc.rgbaB(p), na))
          end
        end
      end
    end
  end
end

-- Pre-extract clean solid frames
local idleFrames = {}
for i = 0, 7 do idleFrames[i] = grabCell(idleSheet, i, S, S, true) end
local runFrames = {}
for i = 0, 5 do runFrames[i] = grabCell(runSheet, i, S, S, true) end

local function framePose(spec)
  local dst = Image(S, S, ColorMode.RGB)
  dst:clear(0)

  -- 1. Shadow on ground
  drawShadow(dst, FOOT_X + spec.shadowDx, FOOT_Y - 1, spec.shadowRx, spec.shadowRy, spec.shadowA)

  -- 2. Back dust layer
  if spec.backDust then
    for _, d in ipairs(spec.backDust) do
      drawDust(dst, d.sheet, d.idx, d.x, d.y, d.scale, d.alpha)
    end
  end

  -- 3. Speed lines behind character
  if spec.backStreaks then
    for _, st in ipairs(spec.backStreaks) do
      drawStreak(dst, st.x, st.y, st.len, st.thick, st.col)
    end
  end

  -- 4. Transform main body
  local anchorY = solidBottomY(spec.src)
  local body = transformBody(spec.src, spec.sx, spec.sy, spec.shear, spec.dx, spec.dy, anchorY)

  -- 5. Afterimage ghosts (drawn behind body)
  if spec.ghosts then
    for _, gh in ipairs(spec.ghosts) do
      local gAnchor = solidBottomY(gh.src or spec.src)
      local gBody = transformBody(gh.src or spec.src, gh.sx or spec.sx, gh.sy or spec.sy, gh.shear or spec.shear, gh.dx, gh.dy, gAnchor)
      local gImg = makeGhost(gBody, gh.alpha, gh.bright)
      blitAlpha(dst, gImg, 0, 0, 1.0)
    end
  end

  -- 6. Main crisp Warrior body
  blitAlpha(dst, body, 0, 0, 1.0)

  -- 7. Front speed streaks (foreground slash wind lines)
  if spec.frontStreaks then
    for _, st in ipairs(spec.frontStreaks) do
      drawStreak(dst, st.x, st.y, st.len, st.thick, st.col)
    end
  end

  -- 8. Front dust layer (skid puffs at brake)
  if spec.frontDust then
    for _, d in ipairs(spec.frontDust) do
      drawDust(dst, d.sheet, d.idx, d.x, d.y, d.scale, d.alpha)
    end
  end

  return dst
end

-- 8-frame Dash Choreography (facing right, foot pivot = 96,132)
local frames = {}

-- Frame 0: Anticipation coil (low crouch, slight lean back, tiny spark behind heel)
frames[1] = framePose{
  src = idleFrames[4], sx = 1.06, sy = 0.89, shear = -0.09, dx = -3, dy = 1,
  shadowDx = -3, shadowRx = 21, shadowRy = 6, shadowA = 78,
  backDust = {
    { sheet = dust1, idx = 4, x = 70, y = 127, scale = 0.55, alpha = 0.72 },
  },
}

-- Frame 1: Explosive launch! Big kick-off dust + forward lean + crisp wind burst
frames[2] = framePose{
  src = runFrames[1], sx = 1.12, sy = 0.93, shear = 0.22, dx = 7, dy = -2,
  shadowDx = 5, shadowRx = 23, shadowRy = 6, shadowA = 62,
  backDust = {
    { sheet = dust2, idx = 0, x = 58, y = 122, scale = 0.78, alpha = 0.95 },
    { sheet = dust1, idx = 1, x = 44, y = 127, scale = 0.58, alpha = 0.85 },
  },
  backStreaks = {
    { x = 30, y = 76,  len = 36, thick = 2, col = C(255, 255, 255, 215) },
    { x = 22, y = 96,  len = 44, thick = 2, col = C(222, 246, 255, 200) },
    { x = 38, y = 115, len = 28, thick = 1, col = C(255, 255, 255, 180) },
  },
  ghosts = {
    { src = idleFrames[4], sx = 1.06, sy = 0.91, shear = 0.08, dx = -13, dy = 0, alpha = 120, bright = false },
  },
}

-- Frame 2: Full speed burst (forward stretch + cool cyan ghost trail)
frames[3] = framePose{
  src = runFrames[2], sx = 1.16, sy = 0.89, shear = 0.29, dx = 11, dy = -4,
  shadowDx = 9, shadowRx = 25, shadowRy = 6, shadowA = 56,
  backDust = {
    { sheet = dust2, idx = 2, x = 50, y = 120, scale = 0.82, alpha = 0.90 },
  },
  backStreaks = {
    { x = 18, y = 69,  len = 48, thick = 2, col = C(255, 255, 255, 225) },
    { x = 12, y = 88,  len = 56, thick = 2, col = C(222, 246, 255, 215) },
    { x = 24, y = 107, len = 44, thick = 2, col = C(102, 198, 232, 195) },
    { x = 36, y = 122, len = 30, thick = 1, col = C(255, 255, 255, 175) },
  },
  ghosts = {
    { src = runFrames[1], sx = 1.13, sy = 0.90, shear = 0.22, dx = -27, dy = -3, alpha = 90, bright = true },
    { src = runFrames[2], sx = 1.15, sy = 0.89, shear = 0.27, dx = -9,  dy = -4, alpha = 148, bright = false },
  },
}

-- Frame 3: Peak dash streak! Maximum readable lean + double cyan ghost + wind slice
frames[4] = framePose{
  src = runFrames[4], sx = 1.17, sy = 0.88, shear = 0.33, dx = 13, dy = -5,
  shadowDx = 11, shadowRx = 27, shadowRy = 6, shadowA = 52,
  backDust = {
    { sheet = dust2, idx = 4, x = 42, y = 119, scale = 0.84, alpha = 0.80 },
  },
  backStreaks = {
    { x = 14, y = 64,  len = 52, thick = 2, col = C(255, 255, 255, 235) },
    { x = 8,  y = 82,  len = 60, thick = 2, col = C(222, 246, 255, 225) },
    { x = 20, y = 101, len = 50, thick = 2, col = C(102, 198, 232, 205) },
    { x = 30, y = 117, len = 36, thick = 1, col = C(255, 255, 255, 190) },
  },
  frontStreaks = {
    { x = 136, y = 108, len = 18, thick = 1, col = C(255, 255, 255, 175) },
    { x = 142, y = 119, len = 14, thick = 1, col = C(222, 246, 255, 160) },
  },
  ghosts = {
    { src = runFrames[2], sx = 1.15, sy = 0.89, shear = 0.28, dx = -34, dy = -4, alpha = 82, bright = true },
    { src = runFrames[4], sx = 1.16, sy = 0.88, shear = 0.31, dx = -11, dy = -5, alpha = 148, bright = false },
  },
}

-- Frame 4: Sustained rush (lowering back toward ground)
frames[5] = framePose{
  src = runFrames[5], sx = 1.14, sy = 0.90, shear = 0.26, dx = 10, dy = -3,
  shadowDx = 9, shadowRx = 24, shadowRy = 6, shadowA = 60,
  backDust = {
    { sheet = dust2, idx = 6, x = 42, y = 118, scale = 0.80, alpha = 0.72 },
    { sheet = dust1, idx = 2, x = 60, y = 126, scale = 0.65, alpha = 0.88 },
  },
  backStreaks = {
    { x = 24, y = 74,  len = 38, thick = 2, col = C(255, 255, 255, 190) },
    { x = 18, y = 94,  len = 46, thick = 2, col = C(222, 246, 255, 180) },
    { x = 32, y = 112, len = 34, thick = 1, col = C(102, 198, 232, 165) },
  },
  ghosts = {
    { src = runFrames[4], sx = 1.14, sy = 0.90, shear = 0.28, dx = -24, dy = -3, alpha = 75, bright = true },
    { src = runFrames[5], sx = 1.13, sy = 0.90, shear = 0.24, dx = -8,  dy = -2, alpha = 124, bright = false },
  },
}

-- Frame 5: Skid / brake dig-in! Lean backward + front dust kick-up
frames[6] = framePose{
  src = runFrames[0], sx = 1.09, sy = 0.91, shear = -0.16, dx = 5, dy = 1,
  shadowDx = 5, shadowRx = 22, shadowRy = 6, shadowA = 72,
  backDust = {
    { sheet = dust2, idx = 7, x = 46, y = 120, scale = 0.75, alpha = 0.58 },
  },
  frontDust = {
    { sheet = dust1, idx = 0, x = 128, y = 125, scale = 0.72, alpha = 0.94 },
    { sheet = dust1, idx = 2, x = 140, y = 129, scale = 0.45, alpha = 0.76 },
  },
  backStreaks = {
    { x = 36, y = 92, len = 26, thick = 1, col = C(222, 246, 255, 135) },
  },
}

-- Frame 6: Recoil / recovery forward settle
frames[7] = framePose{
  src = idleFrames[3], sx = 1.06, sy = 0.94, shear = 0.08, dx = 2, dy = 0,
  shadowDx = 2, shadowRx = 21, shadowRy = 6, shadowA = 70,
  backDust = {
    { sheet = dust2, idx = 9, x = 48, y = 120, scale = 0.65, alpha = 0.45 },
  },
  frontDust = {
    { sheet = dust1, idx = 4, x = 132, y = 124, scale = 0.70, alpha = 0.78 },
  },
}

-- Frame 7: Crisp clean settle back to Idle pose + final dust wisp
frames[8] = framePose{
  src = idleFrames[0], sx = 1.00, sy = 1.00, shear = 0.00, dx = 0, dy = 0,
  shadowDx = 0, shadowRx = 19, shadowRy = 6, shadowA = 68,
  frontDust = {
    { sheet = dust1, idx = 6, x = 134, y = 123, scale = 0.65, alpha = 0.55 },
  },
}

-- Verify no edge clipping on any frame
local clipCount = 0
for i = 1, N do
  local im = frames[i]
  for x = 0, S - 1 do
    if pc.rgbaA(im:getPixel(x, 0)) > 0 or pc.rgbaA(im:getPixel(x, S - 1)) > 0 then clipCount = clipCount + 1 end
  end
  for y = 0, S - 1 do
    if pc.rgbaA(im:getPixel(0, y)) > 0 or pc.rgbaA(im:getPixel(S - 1, y)) > 0 then clipCount = clipCount + 1 end
  end
end
print("Edge clipped pixels: " .. clipCount)

-- 1. Save horizontal sprite sheet PNG (1536x192)
local sheetImg = Image(S * N, S, ColorMode.RGB)
sheetImg:clear(0)
for i = 1, N do
  sheetImg:drawImage(frames[i], Point((i - 1) * S, 0))
end
sheetImg:saveAs(OUT .. "/Warrior_Dash.png")

-- 2. Save .aseprite & animated preview GIF (16 fps = 0.0625s per frame, with subtle grass preview version too)
local spr = Sprite(S, S, ColorMode.RGB)
spr:newEmptyFrame() -- we will resize frames properly below
while #spr.frames < N do spr:newEmptyFrame() end
while #spr.frames > N do spr:deleteFrame(#spr.frames) end
local layer = spr.layers[1]
layer.name = "Dash"
for i = 1, N do
  spr.frames[i].duration = 0.065
  spr:newCel(layer, i, frames[i], Point(0, 0))
end
spr:saveAs(OUT .. "/warrior_dash.aseprite")
spr:saveCopyAs(OUT .. "/warrior_dash_preview.gif")

-- 3. Save zoomed 2x strip over dark grassy backdrop for clear visual QA
local grass = C(110, 140, 88, 255)
local grassAlt = C(102, 132, 82, 255)
local gridW, gridH = S * 4 * 1, S * 2 * 1
local qa = Image(gridW, gridH, ColorMode.RGB)
for y = 0, gridH - 1 do
  for x = 0, gridW - 1 do
    local chk = ((math.floor(x / 16) + math.floor(y / 16)) % 2 == 0)
    qa:drawPixel(x, y, chk and grass or grassAlt)
  end
end
for i = 1, N do
  local col = (i - 1) % 4
  local row = math.floor((i - 1) / 4)
  -- draw thin subtle guide line at foot pivot y=132 and x=96
  local ox, oy = col * S, row * S
  for x = ox + 4, ox + S - 5 do
    putBlend(qa, x, oy + FOOT_Y, C(255, 255, 255, 45))
  end
  blitAlpha(qa, frames[i], ox, oy, 1.0)
end
qa:saveAs(OUT .. "/warrior_dash_qa.png")

print("Saved Warrior_Dash.png, warrior_dash.aseprite, warrior_dash_preview.gif, warrior_dash_qa.png")

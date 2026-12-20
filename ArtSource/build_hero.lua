-- Builds the Hero (plain, unequipped newcomer) from the Tiny Swords Pawn frames.
-- Usage: Aseprite -b --script-param src=<dir with Pawn_*.png> --script-param out=<dir> --script build_hero.lua
local SRC, OUT = app.params.src, app.params.out
local S = 192
local pc = app.pixelColor
local function C(r, g, b, a) return pc.rgba(r, g, b, a or 255) end

local LINE, SKIN_D, SKIN_L = C(22,28,46), C(200,168,118), C(239,225,171)
local BLUE_D, BLUE_L = C(72,88,132), C(70,151,172)
local HAT = { [C(151,123,107)]=true, [C(94,84,85)]=true, [C(173,160,129)]=true, [C(71,65,68)]=true }
local HAIR_D, HAIR_M, HAIR_L = C(74,48,46), C(112,73,54), C(158,108,72)
local SHIRT_D, SHIRT_L = C(163,160,154), C(218,214,198)
local PANTS = C(104,82,72)

local function key(x, y) return y * S + x end
local function inPoly(p, x, y)
  local c, j = false, #p
  for i = 1, #p do
    local a, b = p[i], p[j]
    if (a[2] > y) ~= (b[2] > y) and x < (b[1]-a[1]) * (y-a[2]) / (b[2]-a[2]) + a[1] then c = not c end
    j = i
  end
  return c
end

-- All shapes are in the space of Pawn_Idle frame 0 (mouth corner at 104,100).
local HAIR = { {80,110},{77,105},{73,104},{76,100},{74,95},{76,88},{73,85},{79,82},{81,78},{86,76},{87,72},{93,74},
  {98,70},{101,74},{107,74},{113,77},{118,83},{120,88},{121,94},{117,92},{114,90},{110,95},{107,92},{102,97},{99,94},
  {95,99},{94,104},{91,102},{88,106},{87,111},{84,108} }
local SHADE = { {80,112},{70,104},{70,84},{78,82},{80,88},{79,94},{83,99},{88,99},{92,95},{95,99},{94,105},{87,112} }
local SHINE = { { {88,82},{93,79},{97,79},{93,82},{89,86},{86,86} }, { {100,79},{105,79},{108,81},{104,82},{101,82} },
  { {111,83},{114,85},{116,89},{113,88} } }
local LOCKS = { { {96,97},{98,91},{101,87},{99,92},{98,96} }, { {107,94},{109,90},{112,87},{110,91},{109,95} },
  { {80,88},{83,85},{87,84},{84,87},{81,91} } }

local function grab(img, i)
  local f = Image(S, S, ColorMode.RGB); f:clear(0)
  f:drawImage(img, Point(-i * S, 0)); return f
end

local function components(match)
  local seen, list = {}, {}
  for y = 1, S-2 do for x = 1, S-2 do
    if match(x, y) and not seen[key(x,y)] then
      local q, n = { {x,y} }, 1; seen[key(x,y)] = true
      local c = { x0=x, y0=y, x1=x, y1=y, px=q }
      while n <= #q do
        local p = q[n]; n = n + 1
        c.x0=math.min(c.x0,p[1]); c.x1=math.max(c.x1,p[1]); c.y0=math.min(c.y0,p[2]); c.y1=math.max(c.y1,p[2])
        for _, d in ipairs{ {1,0},{-1,0},{0,1},{0,-1} } do
          local a, b = p[1]+d[1], p[2]+d[2]
          if a > 0 and b > 0 and a < S-1 and b < S-1 and match(a,b) and not seen[key(a,b)] then
            seen[key(a,b)] = true; q[#q+1] = {a,b}
          end
        end
      end
      list[#list+1] = c
    end
  end end
  table.sort(list, function(a, b) return #a.px > #b.px end)
  return list
end

local function analyse(f)
  local function skin(x,y) local p = f:getPixel(x,y); return p == SKIN_D or p == SKIN_L end
  local sk = components(skin)
  local face = sk[1]
  local best
  for _, c in ipairs(components(function(x,y) return f:getPixel(x,y) == LINE end)) do
    if c.x0 > face.x0 and c.x1 < face.x1 and c.y0 >= face.y0 and c.y1 < face.y1 and #c.px > 5 then best = c; break end
  end
  return { face = face, hands = { sk[2], sk[3] }, mx = best.x0, my = best.y0 }
end

local function build(f, a, lagX, lagY)
  local shadow, body, hair, hands = Image(S,S), Image(S,S), Image(S,S), Image(S,S)
  for _, im in ipairs{shadow, body, hair, hands} do im:clear(0) end
  local ox, oy, face = a.mx - 104, a.my - 100, a.face
  local function warp(p)
    local r = {}
    for i, v in ipairs(p) do
      local w = math.max(0, (96 - v[2]) / 26)
      r[i] = { v[1] + ox + lagX*w, v[2] + oy + lagY*w }
    end
    return r
  end

  -- hands sit on their own layer so they stay in front of the hair
  local handPx = {}
  for _, h in ipairs(a.hands) do if h and #h.px > 4 then
    for _, p in ipairs(h.px) do hands:drawPixel(p[1], p[2], f:getPixel(p[1], p[2])); handPx[key(p[1],p[2])] = true end
    for _, p in ipairs(h.px) do for dx=-2,2 do for dy=-2,2 do if math.abs(dx)+math.abs(dy) <= 2 then
      local x, y = p[1]+dx, p[2]+dy
      if f:getPixel(x,y) == LINE and hands:getPixel(x,y) == 0 then hands:drawPixel(x, y, LINE) end
    end end end end
  end end

  -- body: drop the cap, keep the rest
  local blueBottom = 0
  for y=0,S-1 do for x=0,S-1 do if f:getPixel(x,y) == BLUE_D then blueBottom = math.max(blueBottom, y) end end end
  for y = 0, S-1 do for x = 0, S-1 do
    local p = f:getPixel(x,y)
    local al = pc.rgbaA(p)
    if al > 0 and al < 255 then shadow:drawPixel(x, y, p)
    elseif al == 255 and not handPx[key(x,y)] then
      if HAT[p] then
        if y > face.y1 then body:drawPixel(x, y, SHIRT_D) end
      elseif p == BLUE_D then body:drawPixel(x, y, y >= blueBottom - 2 and PANTS or SHIRT_D)
      elseif p == BLUE_L then body:drawPixel(x, y, SHIRT_L)
      elseif p == LINE then
        local near = y > face.y1 + 2
        for dx=-2,2 do for dy=-2,2 do
          local q = f:getPixel(x+dx, y+dy)
          if math.abs(dx)+math.abs(dy) <= 2 and (q == BLUE_D or q == BLUE_L or ((q == SKIN_D or q == SKIN_L) and not handPx[key(x+dx,y+dy)])) then near = true end
        end end
        if near then body:drawPixel(x, y, p) end
      else body:drawPixel(x, y, p) end
    end
  end end
  -- forehead that the cap used to cover
  for y = face.y0 - 4, face.y0 + 5 do for x = 94 + ox, 117 + ox do
    local p = body:getPixel(x,y)
    if (p == 0 or p == LINE) and not (x >= 116+ox) and y < 97 + oy then body:drawPixel(x, y, SKIN_D) end
  end end

  -- cheek and jaw that the ear flap used to cover
  for y = 95 + oy, face.y1 - 1 do for x = 88 + ox, 97 + ox do
    local p = body:getPixel(x,y)
    if (p == 0 or p == LINE) and (x < 96 + ox or y > 103 + oy) and not (y == face.y1 - 1 and x < 90 + ox) then body:drawPixel(x, y, SKIN_D) end
  end end
  for x = 87 + ox, 96 + ox do for y = face.y1, face.y1 + 1 do body:drawPixel(x, y, LINE) end end
  -- flap outline left over on the shirt
  for y = face.y1 + 2, blueBottom - 3 do for x = 85 + ox, 97 + ox do
    local p, hat = body:getPixel(x,y), false
    for dx=-2,2 do for dy=-2,2 do if HAT[f:getPixel(x+dx,y+dy)] then hat = true end end end
    if hat and (p == LINE or p == 0) and x > 85 + ox then body:drawPixel(x, y, SHIRT_D) end
  end end

  for y = face.y1 + 3, blueBottom - 3 do for x = 86 + ox, 98 + ox do
    if body:getPixel(x,y) == LINE and body:getPixel(x,y-1) == SHIRT_D and body:getPixel(x,y+1) == SHIRT_D then body:drawPixel(x, y, SHIRT_D) end
  end end

  -- hair
  local H, SH = warp(HAIR), warp(SHADE)
  local inside = {}
  for y = 40, 130 do for x = 50, 140 do
    if inPoly(H, x+0.5, y+0.5) then
      inside[key(x,y)] = true
      local c = inPoly(SH, x+0.5, y+0.5) and HAIR_D or HAIR_M
      for _, s in ipairs(SHINE) do if inPoly(warp(s), x+0.5, y+0.5) then c = HAIR_L end end
      for _, s in ipairs(LOCKS) do if inPoly(warp(s), x+0.5, y+0.5) then c = HAIR_D end end
      hair:drawPixel(x, y, c)
    end
  end end
  for y = 40, 130 do for x = 50, 140 do if not inside[key(x,y)] then
    local d = 9
    for dx=-2,2 do for dy=-2,2 do if inside[key(x+dx,y+dy)] then d = math.min(d, math.abs(dx)+math.abs(dy)) end end end
    local onFace = x >= 95+ox and x <= 116+ox and y >= 90+oy
    if d <= (onFace and 1 or 2) then hair:drawPixel(x, y, LINE) end
  end end end
  -- ear
  local EAR = { "..##..", ".#LL#.", "#LLLD#", "#LDLD#", "#LLD#.", ".#D#..", "..#..." }
  for r, row in ipairs(EAR) do for c = 1, #row do
    local ch = row:sub(c,c)
    local col = ch == "#" and LINE or ch == "L" and SKIN_L or ch == "D" and SKIN_D
    if col then hair:drawPixel(87 + ox + c, 99 + oy + r, col) end
  end end
  -- close pinholes: transparent pixels not reachable from the canvas edge
  local function open(x,y) return body:getPixel(x,y)==0 and hair:getPixel(x,y)==0 and hands:getPixel(x,y)==0 end
  local holes = components(open)
  for i = 2, #holes do if #holes[i].px <= 14 and holes[i].y1 < blueBottom then for _, p in ipairs(holes[i].px) do
    body:drawPixel(p[1], p[2], p[2] > face.y1 and SHIRT_D or SKIN_D)
  end end end
  return shadow, body, hair, hands
end

local function load(name) local s = app.open(SRC.."/"..name); local im = Image(s.spec); im:clear(0); im:drawSprite(s, 1); local n = s.width // S; s:close(); return im, n end
local frames, tags = {}, {}
for _, t in ipairs{ {"Pawn_Idle.png","Idle"}, {"Pawn_Run.png","Run"} } do
  local img, n = load(t[1])
  local fs = {}
  for i = 0, n-1 do fs[i] = grab(img, i); fs[i] = { img = fs[i], a = analyse(fs[i]) } end
  tags[#tags+1] = { name = t[2], from = #frames+1, to = #frames+n }
  for i = 0, n-1 do
    local p, c = fs[(i-1) % n].a, fs[i].a
    local function cl(v, m) return math.max(-m, math.min(m, v)) end
    frames[#frames+1] = { build(fs[i].img, c, cl((p.mx - c.mx) * 0.5, 1.5), cl((p.my - c.my) * 0.55, 2)) }
    print(t[2], i, c.mx, c.my)
  end
end

local spr = Sprite(S, S, ColorMode.RGB)
spr.filename = OUT.."/Hero.aseprite"
for i = 2, #frames do spr:newEmptyFrame() end
for _, fr in ipairs(spr.frames) do fr.duration = 0.1 end
local names = { "Shadow", "Body", "Hair", "Hands" }
for li, n in ipairs(names) do
  local layer = li == 1 and spr.layers[1] or spr:newLayer()
  layer.name = n
  for i = 1, #frames do spr:newCel(layer, i, frames[i][li], Point(0,0)) end
end
for _, t in ipairs(tags) do local g = spr:newTag(t.from, t.to); g.name = t.name end
spr:saveAs(OUT.."/Hero.aseprite")

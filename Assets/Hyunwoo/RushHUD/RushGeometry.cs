using System;
using System.Collections.Generic;

namespace NewBBangin.RushHUD
{
    internal enum Element { Biome, Speed, Boost, Distance }
    internal enum Motion { Static, Zone, Digits, Step, Streak, Pulse, Bearing, Needle, Spin }

#pragma warning disable CS0649
    [Serializable]
    internal sealed class RushLayout
    {
        public int id, zone;
        public string name;
        public Tile[] textures;
        public Group[] parts;
    }

    [Serializable]
    internal sealed class Group
    {
        public Element part;
        public float x, y, r, move, lean;
        public int enter;
        public Layer[] layers;
    }

    [Serializable]
    internal sealed class Layer
    {
        public Motion op;
        public int t, idx, hot, pad, edge;
        public float x, y, r, alpha;
        public float dx, dy, k, seq, rate, radius, from, span;
        public float lag, aw, limit;
    }

    [Serializable]
    internal struct Tile
    {
        public float w, h, u0, v0, u1, v1;
    }
#pragma warning restore CS0649

    internal struct Readout
    {
        public int biome, speed, percent, meters;
        public float ratio, phase, heat, entry, turn;
        public int visible;

        // 오버차지: 100%를 넘은 충전분(0~1)이 프레임 밖으로 뻗어 나가는 칸
        public float spill, spillSpacing, pop;
        public int spillSegments;
    }

    internal struct Quad
    {
        public int tile;
        public float alpha, x, y, widthX, widthY, heightX, heightY;
        public bool overflow; // 오버차지 색으로 물들일 조각
    }

    internal sealed class RushGeometry
    {
        public const float PopSeconds = .22f;

        public readonly List<Quad> Quads = new List<Quad>(260);
        private readonly int[] _digits = new int[8];
        private RushLayout _layout;
        private Readout _state;
        private Element _part;
        private float _fade, _x, _y, _xx, _xy, _yx, _yy;
        private const float Rad = (float)(Math.PI / 180.0);

        public static float Ease(float value)
        {
            if (value <= 0) return 0;
            if (value >= 1) return 1;
            return value * value * (3 - 2 * value);
        }

        private static float Limit(float value)
        {
            return Math.Max(0f, Math.Min(1f, value));
        }

        public void Build(RushLayout layout, Readout state)
        {
            Quads.Clear();
            _layout = layout;
            _state = state;
            if (layout == null || layout.parts == null || layout.textures == null) return;

            foreach (Group group in layout.parts)
            {
                if (group == null || group.layers == null) continue;
                _part = group.part;
                if ((state.visible & (1 << (int)_part)) == 0) continue;
                if (!PlaceGroup(group)) continue;

                foreach (Layer layer in group.layers)
                {
                    if (layer != null) DrawLayer(layer);
                }

                if (_part == Element.Boost && state.spill > 0f) DrawOverflow(group);
            }
        }

        private float Kick => _state.spill > 0f ? 1f - Ease(_state.pop / PopSeconds) : 0f;

        // 100%를 넘은 만큼 마지막 게이지 칸 너머(프레임 밖)로 칸을 이어 붙인다.
        // 다 찬 칸은 반짝이며 고정되고, 채워지는 중인 칸은 앞 칸에서 밀려 나오며 커진다.
        private void DrawOverflow(Group group)
        {
            Layer last = null, prev = null, glow = null;
            foreach (Layer layer in group.layers)
            {
                if (layer == null || layer.op != Motion.Step || layer.hot != 0) continue;
                if (last == null || layer.k > last.k)
                {
                    prev = last;
                    last = layer;
                }
                else if (prev == null || layer.k > prev.k)
                {
                    prev = layer;
                }
            }
            if (last == null || prev == null) return;

            foreach (Layer layer in group.layers)
            {
                if (layer != null && layer.op == Motion.Step && layer.hot != 0 &&
                    layer.x == last.x && layer.y == last.y) glow = layer;
            }

            int tile = glow != null ? glow.t : last.t;
            float rate = glow != null && glow.rate != 0 ? glow.rate : 12f;
            float spacing = _state.spillSpacing <= 0f ? 1f : _state.spillSpacing;
            float stepX = (last.x - prev.x) * spacing;
            float stepY = (last.y - prev.y) * spacing;
            float seqStep = last.seq - prev.seq;
            float baseAlpha = _fade * last.alpha;
            int segments = Math.Max(1, _state.spillSegments);
            float total = Limit(_state.spill) * segments;
            int full = Math.Min(segments, (int)Math.Floor(total + .0001f));
            float kick = Kick;

            for (int i = 1; i <= full; i++)
            {
                bool newest = i == full;
                float size = 1f + .02f * i + (newest ? .45f * kick : 0f);
                float x = last.x + stepX * i;
                float y = last.y + stepY * i;
                Quad body = Axes(x, y, last.r, baseAlpha, 1f, size);
                body.overflow = true;
                Stamp(body, tile, 0);

                float wave = .5f + .5f * (float)Math.Cos(_state.phase * rate - (last.seq + seqStep * i) * 5.4f);
                float w2 = wave * wave;
                float shine = .4f * w2 * w2 + (newest ? kick : 0f);
                if (shine > .01f) Stamp(Axes(x, y, last.r, baseAlpha * shine, 1f, size), tile, 0);
            }

            float part = total - full;
            if (full >= segments || part <= .001f) return;

            int next = full + 1;
            float grow = Ease(part);
            float slide = full + grow;
            Quad bud = Axes(last.x + stepX * slide, last.y + stepY * slide, last.r,
                            baseAlpha * (.25f + .75f * part), 1f, (.5f + .5f * grow) * (1f + .02f * next));
            bud.overflow = true;
            Stamp(bud, tile, 0);
        }

        private bool PlaceGroup(Group group)
        {
            float x = group.x;
            float y = group.y;
            float angle = group.r;
            float sx = 1;
            float sy = 1;
            _fade = 1;

            if (_part == Element.Biome)
            {
                float show = Ease(_state.entry / .325f);
                float hide = Ease((_state.entry - 2.68f) / .44f);
                float t = 1 - show;
                _fade = show * (1 - hide);
                if (_fade <= 0) return false;
                float spring = (float)Math.Sin(Limit((_state.entry - .22f) / .24f) * Math.PI);
                switch (group.enter)
                {
                    case 1:
                        x += -199 * t + 15 * spring - 150 * hide;
                        break;
                    case 2:
                        x += 199 * t - 15 * spring + 150 * hide;
                        break;
                    case 3:
                        sy = .33f + .67f * show;
                        sx = 1.22f - .22f * show;
                        y += 28 * t + 22 * hide;
                        break;
                    case 4:
                        sx = .52f + .48f * show + .04f * spring;
                        sy = .48f + .52f * show + .04f * spring;
                        y += 54 * t - 25 * hide;
                        angle += t * 5;
                        break;
                    default:
                        y += -90 * t + 7 * spring - 48 * hide;
                        break;
                }
            }
            else
            {
                float side = x < 750 ? -8 : x > 850 ? 8 : 0;
                x += (-_state.turn * 12 + _state.heat * side) * group.move;
                y += group.move * (_state.heat * 4 + (float)Math.Sin(_state.phase * 4.1) * _state.ratio * 1.1f);
                angle -= group.move * _state.turn * 1.8f;
                if (_part == Element.Boost)
                {
                    sx += _state.heat * .026f;
                    float kick = Kick; // 넘친 칸이 하나 꽉 찰 때마다 프레임이 툭 튕긴다
                    x += kick * 5f * (float)Math.Cos(_state.pop * 55f);
                }
            }

            float c = (float)Math.Cos(angle * Rad);
            float s = (float)Math.Sin(angle * Rad);
            _x = x;
            _y = y;
            _xx = c * sx;
            _xy = s * sx;
            _yx = (c * group.lean - s) * sy;
            _yy = (s * group.lean + c) * sy;
            return true;
        }

        private void DrawLayer(Layer layer)
        {
            float x = layer.x;
            float y = layer.y;
            float angle = layer.r;
            float alpha = _fade * layer.alpha;
            float stretch = 1;
            float speed = _state.ratio;
            float heat = _state.heat;
            float phase = _state.phase;
            float value = _part == Element.Boost ? Math.Min(1f, _state.percent / 100f) : speed;

            switch (layer.op)
            {
                case Motion.Zone:
                    if (layer.idx != _state.biome) return;
                    break;
                case Motion.Step:
                    if (layer.hot == 0)
                    {
                        if (value < layer.k) return;
                    }
                    else
                    {
                        bool firing = heat > .34f;
                        if (!firing && _state.percent < 100) return;
                        float rate = layer.rate == 0 ? 12 : layer.rate;
                        float wave = .5f + .5f * (float)Math.Cos(phase * rate - layer.seq * 5.4f);
                        float w2 = wave * wave;
                        alpha *= firing ? heat * w2 * w2 * wave : .18f + .7f * w2;
                    }
                    break;
                case Motion.Needle:
                    angle += value * layer.span;
                    break;
                case Motion.Spin:
                    angle += phase * layer.rate;
                    break;
                case Motion.Bearing:
                    float position = (layer.seq + phase * layer.rate) % 1;
                    float radians = (layer.from + position * layer.span) * Rad;
                    x += layer.radius * (float)Math.Cos(radians);
                    y += layer.radius * (float)Math.Sin(radians);
                    alpha *= Limit(Math.Min(position, 1f - position) * 24f);
                    break;
                case Motion.Streak:
                    float t = (layer.seq + phase * (layer.rate == 0 ? 1 : layer.rate)) % 1;
                    x += layer.dx * t;
                    y += layer.dy * t;
                    alpha *= Limit(Math.Min(t * 6, (1 - t) * 4)) * (.13f + .49f * speed + .38f * heat);
                    stretch = .33f + .72f * speed + .45f * heat;
                    break;
                case Motion.Pulse:
                    alpha *= Math.Max(heat, value) * (.82f + .18f * (float)Math.Sin(phase * 9));
                    break;
                case Motion.Digits:
                    if (layer.lag > 0)
                    {
                        x -= layer.lag * (.18f + speed + .7f * heat);
                        alpha *= Limit(speed + .5f * heat);
                    }
                    break;
            }

            if (alpha <= .002f) return;
            Quad axes = Axes(x, y, angle, alpha, stretch, 1f);

            if (layer.op == Motion.Digits)
            {
                axes.overflow = _part == Element.Boost && _state.percent > 100;
                DrawNumber(axes, layer);
            }
            else Stamp(axes, layer.t, 0);
        }

        private Quad Axes(float x, float y, float angle, float alpha, float stretch, float size)
        {
            float centerX = _x + x * _xx + y * _yx;
            float centerY = _y + x * _xy + y * _yy;
            float c = angle == 0 ? 1 : (float)Math.Cos(angle * Rad);
            float s = angle == 0 ? 0 : (float)Math.Sin(angle * Rad);
            return new Quad
            {
                alpha = Limit(alpha),
                x = centerX,
                y = centerY,
                widthX = (_xx * c + _yx * s) * stretch * size,
                widthY = (_xy * c + _yy * s) * stretch * size,
                heightX = (_yx * c - _xx * s) * size,
                heightY = (_yy * c - _xy * s) * size
            };
        }

        private void DrawNumber(Quad axes, Layer layer)
        {
            int value = _part == Element.Distance ? _state.meters :
                        _part == Element.Boost ? _state.percent : _state.speed;
            int count = 0;
            value = Math.Max(0, Math.Min(_part == Element.Distance ? 999999 : 999, value));
            bool separate = _part == Element.Distance && layer.pad == 0 && value >= 1000;

            do
            {
                if (count == 3 && separate) _digits[count++] = 10;
                _digits[count++] = value % 10;
                value /= 10;
            } while (value > 0);

            while (count < layer.pad && count < _digits.Length) _digits[count++] = 0;
            float total = (count - (separate ? .5f : 0)) * layer.aw;
            if (layer.limit > 0 && total > layer.limit)
            {
                axes.widthX *= layer.limit / total;
                axes.widthY *= layer.limit / total;
            }

            float x = layer.edge == 1 ? 0 : layer.edge == 2 ? -total : -total * .5f;
            for (int i = count - 1; i >= 0; i--)
            {
                int digit = _digits[i];
                float w = digit == 10 ? layer.aw * .5f : layer.aw;
                Stamp(axes, layer.t + digit, x + w * .5f);
                x += w;
            }
        }

        private void Stamp(Quad quad, int id, float offset)
        {
            if (id < 0 || id >= _layout.textures.Length) return;
            Tile t = _layout.textures[id];
            quad.tile = id;
            quad.x += (offset - t.w * .5f) * quad.widthX - t.h * .5f * quad.heightX;
            quad.y += (offset - t.w * .5f) * quad.widthY - t.h * .5f * quad.heightY;
            quad.widthX *= t.w;
            quad.widthY *= t.w;
            quad.heightX *= t.h;
            quad.heightY *= t.h;
            Quads.Add(quad);
        }
    }
}

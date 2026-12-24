# 3D asset slots (obstacles) per world
Obstacle slots: `box` (small solid), `car` (big solid), `wall` (wide wall / rock row), `ramp`, `pad`.
Drop a prefab into the ArtRegistry with the key `<slot>_w<world>` (world 0 city, 1 forest, 2 snow, 3 bathroom), e.g. `car_w0`, `box_w1`, `box_w2`, `car_w3`.
Missing keys fall back to world props (forest/snow stumps, bathroom fixtures) and then the placeholder. Colliders follow the model's real bounds.

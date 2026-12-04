# Copilot 작업 규칙

전체 규칙은 저장소 맨 위 `AGENTS.md`에 있다. 그중 가장 중요한 것:

**그림 방침: 실사 로우폴리 (예외 없음).**
- 부피가 있는 물체는 저폴리 입체(`RaycastBox2D`, `RaycastMesh2D`)로 만들고, 실제 크기(맵 한 칸 = 2.1 m)를 따른다.
- 텍스처는 사진을 줄인 저해상도로 쓴다 (`Assets/Retro Shaders Pro/Demo/Textures/`, `Assets/Hyunwoo/Raycasting2D/Textures/`). 점 필터 그대로.
- 만화풍, 굵은 외곽선, 단색 동그라미를 겹쳐 만든 잎·덤불, 부피 있는 물체를 빌보드(`RaycastSprite2D`) 한 장으로 세우는 것은 하지 않는다.
- 팀원이 직접 그린 그림은 허락 없이 바꾸지 않는다.

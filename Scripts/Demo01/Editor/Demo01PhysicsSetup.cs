using UnityEditor;
using UnityEngine;

/// <summary>在编辑模式下通过菜单配置 Demo01。场景改动留给操作者保存，创建的配置和材质资源会直接写入项目。</summary>
public static class Demo01PhysicsSetup
{
    private const string Menu = "Tools/Demo01/Set Up Player Physics"; // 配置本体物理组件的菜单路径，供两个 MenuItem 共用。

    /// <summary>为当前测试场景中的本体配置动态刚体、实体碰撞盒、移动参数和显示节点。</summary>
    [MenuItem(Menu)]
    public static void Configure() => ConfigureScene(false);

    /// <summary>配置本体、占位图和第 6 步的机关层级，复用场景中已有的试验压板。</summary>
    [MenuItem("Tools/Demo01/Set Up Step 6")]
    public static void ConfigureStep6() => ConfigureScene(true);

    /// <summary>两个菜单共用本体配置流程，只查找一次当前场景的关卡入口。</summary>
    /// <param name="includePlates">选择第 6 步菜单时为 true，本体配置完成后继续搭建压板。</param>
    private static void ConfigureScene(bool includePlates)
    {
        // 从关卡入口找到实际绑定的本体，避免依赖对象名称或当前选中的物体。
        var root = Object.FindObjectOfType<SimulationRoot>();
        if (root == null || root.playerController == null)
        {
            Debug.LogError("请打开 Demo01 场景并检查 SimulationRoot 的玩家引用。");
            return;
        }

        // 组件挂在角色根节点，配置和物理材质作为独立资源存放，便于复用和调参。
        CharacterMotor2D motor = root.playerController;
        GameObject player = motor.gameObject;
        const string directory = "Assets/Demo01Settings"; // 存放运动配置和物理材质的资源目录。
        if (!AssetDatabase.IsValidFolder(directory))
            AssetDatabase.CreateFolder("Assets", "Demo01Settings");

        // 把本次修改归入同一个撤销组，方便一次撤销本体的场景改动。
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set Up Player Physics");

        // 已绑定的移动配置优先保留。仅在缺少引用时查找默认资源。
        if (motor.config == null)
        {
            const string path = directory + "/CharacterMovement.asset"; // 本体未绑定配置时使用的默认路径。
            MovementConfig config = AssetDatabase.LoadAssetAtPath<MovementConfig>(path);
            // 磁盘上也没有默认资源时才创建，重复执行不会覆盖已调好的参数。
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<MovementConfig>();
                AssetDatabase.CreateAsset(config, path);
            }
            // 修改场景组件的资源引用前记录原值，以便通过 Undo 恢复。
            Undo.RecordObject(motor, "Assign movement");
            motor.config = config;
        }

        // 已有刚体直接复用。新增组件通过 Undo 注册，随后统一应用试验场景的物理参数。
        if (!player.TryGetComponent(out Rigidbody2D body))
            body = Undo.AddComponent<Rigidbody2D>(player);
        Undo.RecordObject(body, "Set up Rigidbody2D");
        // 本体和由它克隆的回声使用等质量动态刚体，由 Physics2D 求解双方的推挤。
        body.bodyType = RigidbodyType2D.Dynamic;
        body.simulated = true;
        body.mass = 1f;
        // 水平制动由运动组件控制。冻结旋转可保持碰撞盒直立，脚底检测也依赖这个前提。
        body.drag = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        // 将配置中的向下加速度换算为全局重力的倍率，与角色 Awake 的换算一致。
        body.gravityScale = motor.config.gravity / -Physics2D.gravity.y;
        // 当前试验使用离散碰撞，显示位置跟随每次固定步结算结果。
        body.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
        body.interpolation = RigidbodyInterpolation2D.None;

        // 使用根节点上居中的实体盒。尺寸以世界单位为基准，角色根节点保持单位缩放。
        if (!player.TryGetComponent(out BoxCollider2D box))
            box = Undo.AddComponent<BoxCollider2D>(player);
        Undo.RecordObject(box, "Set up BoxCollider2D");
        box.isTrigger = false;
        box.size = new Vector2(0.6f, 1.6f);
        box.offset = Vector2.zero;

        // 仅在未指定物理材质时绑定共用材质，避免覆盖场景里已有的自定义引用。
        if (box.sharedMaterial == null)
        {
            const string path = directory + "/CharacterPhysicsMaterial.physicsMaterial2D"; // 默认碰撞材质的资源路径。
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (material == null)
            {
                // 零摩擦减少贴墙下落时的阻滞，零弹性避免落地反弹。
                material = new PhysicsMaterial2D { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(material, path);
            }
            box.sharedMaterial = material;
        }

        // 把旧版根节点的图像迁移到 Visual。以后缩放或翻转显示节点时，实体碰撞盒保持原尺寸。
        if (player.TryGetComponent(out SpriteRenderer sprite) && player.transform.Find("Visual") == null)
        {
            var visual = new GameObject("Visual") { layer = player.layer };
            Undo.RegisterCreatedObjectUndo(visual, "Create Visual");
            Undo.SetTransformParent(visual.transform, player.transform, "Parent Visual");
            visual.transform.localPosition = Vector3.zero;
            // 先复制贴图、颜色、排序等序列化属性，再移除原渲染组件，避免同一个角色画两遍。
            EditorUtility.CopySerialized(sprite, Undo.AddComponent<SpriteRenderer>(visual));
            Undo.DestroyObjectImmediate(sprite);
        }

        // 合并本次本体修改的撤销记录，并选中 Player 供 Inspector 检查。
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = player;

        // 仅第 6 步需要压板，单独配置本体时保留原来的关卡布局。
        if (includePlates) ConfigurePlates(root);
    }

    /// <summary>设置本体的占位图与碰撞层，在机关系统下搭建第一个压板谜题。</summary>
    /// <param name="root">已配置好本体的关卡入口，只需关联一次机关系统。</param>
    private static void ConfigurePlates(SimulationRoot root)
    {
        // 取出刚配置好的本体和碰撞盒，沿用同一份尺寸设置占位图。
        var motor = root.playerController;
        var box = motor.GetComponent<BoxCollider2D>();
        // 保留原有额外层并加入 MovingPlatform，运行时克隆的回声会继承同一设置。
        box.includeLayers |= LayerMask.GetMask("MovingPlatform");

        // 试验用方形贴图按实体盒宽高缩放。仅调整显示节点，让金色本体与青色回声容易区分。
        var visual = motor.GetComponentInChildren<SpriteRenderer>();
        Undo.RecordObject(visual.transform, "Size placeholder");
        visual.transform.localScale = new Vector3(box.size.x, box.size.y, 1f);
        Undo.RecordObject(visual, "Tint player");
        visual.color = new Color(1f, 0.87f, 0.47f);
        visual.sortingOrder = 3;

        // 旧场景只有两块散放的压板。把入口绑定到同一场景的机关系统，后续新增机关无需逐个绑定。
        var sceneRoots = root.gameObject.scene.GetRootGameObjects();
        if (!root.mechanisms)
        {
            var container = System.Array.Find(sceneRoots, node => node.name == "Mechanisms");
            if (!container)
            {
                container = new GameObject("Mechanisms");
                Undo.RegisterCreatedObjectUndo(container, "Create mechanisms");
            }

            if (!container.TryGetComponent(out MechanismSystem system))
                system = Undo.AddComponent<MechanismSystem>(container);
            Undo.RecordObject(root, "Assign mechanism system");
            root.mechanisms = system;
        }

        // 只配置示例组，保留已调好的触发模式、联动事件以及其他谜题。
        var puzzle = root.mechanisms.transform.Find("Puzzle01");
        if (!puzzle)
        {
            puzzle = new GameObject("Puzzle01").transform;
            Undo.RegisterCreatedObjectUndo(puzzle.gameObject, "Create puzzle");
            Undo.SetTransformParent(puzzle, root.mechanisms.transform, "Parent puzzle");
            puzzle.localPosition = Vector3.zero;
        }
        if (!puzzle.TryGetComponent<PressurePlateGroup>(out _))
            Undo.AddComponent<PressurePlateGroup>(puzzle.gameObject);

        // 只有示例关卡的初始布局使用固定名称与坐标，运行时依靠父子关系识别机关。
        EnsurePlate(puzzle, sceneRoots, "A", -4f, visual.sprite);
        EnsurePlate(puzzle, sceneRoots, "B", 0f, visual.sprite);
        Selection.activeGameObject = puzzle.gameObject;
    }

    /// <summary>将旧版根节点压板移入示例组。缺少压板时才创建触发区和指示灯。</summary>
    /// <param name="puzzle">示例压板所属的谜题节点。</param>
    /// <param name="sceneRoots">配置前的场景根节点，用于查找旧版压板。</param>
    /// <param name="label">压板在界面上的短标记，也用于确定示例物体名称。</param>
    /// <param name="x">新建压板的中心世界 X 坐标，已有压板保留原位置。</param>
    /// <param name="square">绘制灯条的方形占位图，由本体的显示组件提供。</param>
    private static void EnsurePlate(Transform puzzle, GameObject[] sceneRoots, string label, float x, Sprite square)
    {
        // 重复运行菜单时沿用组内的板。迁移旧板时保留世界位置、检测盒和灯的引用。
        string name = "Plate " + label;
        if (puzzle.Find(name)) return;
        var oldPlate = System.Array.Find(sceneRoots, node => node.name == name);
        if (oldPlate && oldPlate.TryGetComponent(out PressurePlate existing))
        {
            Undo.SetTransformParent(oldPlate.transform, puzzle, "Group existing plate");
            Undo.RecordObject(existing, "Label pressure plate");
            existing.label = label;
            return;
        }

        // 新板放到静态场景层，挂到谜题节点下以便开局时自动收集。
        var go = new GameObject(name) { layer = LayerMask.NameToLayer("StaticWorld") };
        Undo.RegisterCreatedObjectUndo(go, "Create pressure plate");
        Undo.SetTransformParent(go.transform, puzzle, "Parent pressure plate");
        // 中心高度为 0.07，检测区总高为 0.14，底边刚好贴着地面。触发器不阻挡角色。
        go.transform.position = new Vector3(x, 0.07f, 0f);
        var trigger = go.AddComponent<BoxCollider2D>();
        trigger.size = new Vector2(1.5f, 0.14f);
        trigger.isTrigger = true;

        // 灯条单独缩放，避免改变父节点上负责判定的碰撞盒尺寸。
        var plate = go.AddComponent<PressurePlate>();
        plate.label = label;
        var lamp = new GameObject("Lamp");
        lamp.transform.SetParent(go.transform, false);
        lamp.transform.localScale = new Vector3(1.5f, 0.125f, 1f);
        plate.lamp = lamp.AddComponent<SpriteRenderer>();
        plate.lamp.sprite = square;
        // 排序值高于本体占位图，便于脚踩上去时仍能看清灯色。初始按空闲状态显示。
        plate.lamp.sortingOrder = 4;
        plate.Display(false);
    }

    /// <summary>同时控制两个菜单项的可用状态，避免运行过程中修改场景配置。</summary>
    /// <returns>编辑器未运行且没有准备进入 Play 模式时返回 true。</returns>
    [MenuItem("Tools/Demo01/Set Up Step 6", true)]
    [MenuItem(Menu, true)]
    private static bool CanConfigure() => !EditorApplication.isPlayingOrWillChangePlaymode;
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  public enum CustomerMood { Waiting, Impatient, Happy, Neutral, Unhappy }

  // MOT khach hang: tu tao hinh (khoi tam), tu di toi cho dung, nhun nhay khi cho, ve bong bong goi mon va cam xuc.
  // Khong biet gi ve don hang hay tay: CustomerQueueManager ra lenh, khach chi "dien".
  // MOI: di bo that (WalkAnimator), quay mat theo huong di, bong bong co them mon phu (khoai / nuoc).
  public class CustomerView : MonoBehaviour
  {
    private const float HeadY = 1.75f;
    private const float WalkSpeed = 4f;
    private const float ModelHeight = 3.8f;   // chieu cao khach dung model (chan o via he, y = -1.5)
    private const float ModelFeetY = -1.5f;

    private FoodTruckEnvironment _env;
    private Func<IngredientType, ModelSlot> _ingredientModel;
    private Transform _body;      // than + dau: nhun khi di, nhay khi vui, quay theo huong di
    private Transform _head;
    private Transform _bubble;
    private Transform _bubbleBack;
    private Transform _content;   // noi dung bong bong (ve lai khi doi)
    private Transform _held;      // burger dang cam tren tay
    private Transform _mouth;
    private Transform _browLeft, _browRight;
    private Transform _patienceBar;
    private Renderer _patienceRenderer;
    private MoodIcon _moodIcon;   // icon cam xuc canh dau (vui / buon / sot ruot)
    private WalkAnimator _walker; // chi co khi khach dung model
    private float _targetX;
    private float _phase;
    private float _moodTime;
    private float _facingYaw;     // goc quay than theo huong di (0 = nhin ve nguoi choi)

    public CustomerMood Mood { get; private set; }
    public bool HasArrived => Mathf.Abs(transform.position.x - _targetX) < 0.02f;

    // look = 0, 1, 2: ba kieu khach (mau ao, da, toc khac nhau)
    // model = null hoac khong dung duoc => ve khach ghep khoi
    public void Build(FoodTruckEnvironment env, int look, ModelSlot model = null,
      Func<IngredientType, ModelSlot> ingredientModel = null)
    {
      _ingredientModel = ingredientModel;
      _env = env;
      _targetX = transform.position.x;
      _phase = UnityEngine.Random.Range(0f, 6f);

      _body = Child("Body", transform, Vector3.zero);
      if (!TryBuildModel(model)) BuildBlocks(look);

      _held = Child("HeldBurger", _body, new Vector3(0f, 0.75f, -0.45f));

      var whiteBubble = env.SharedMaterial(Color.white, 0.3f);
      // Model nhan vat thuong co dau to: day bong bong ra xa hon va len TRUOC mat de khong bi che
      var bubbleAt = _head != null ? new Vector3(-1.0f, 1.55f, -0.15f) : new Vector3(-1.3f, 1.6f, -0.9f);
      _bubble = Child("Bubble", transform, bubbleAt);
      _bubbleBack = Box("Back", _bubble, Vector3.zero, new Vector3(0.8f, 1.05f, 0.05f), whiteBubble);
      Box("Tail", _bubble, new Vector3(0.4f, -0.15f, 0.01f), new Vector3(0.18f, 0.18f, 0.03f), whiteBubble)
        .localEulerAngles = new Vector3(0f, 0f, 45f);
      _content = Child("Content", _bubble, Vector3.zero);
      _bubble.gameObject.SetActive(false);

      // Icon cam xuc dat ben phai dau (bong bong o ben trai); an khi dang cho binh thuong
      _moodIcon = MoodIcon.Create(transform, env, new Vector3(0.95f, 1.95f, -0.3f));
    }

    // Khach tam ghep tu khoi hinh
    private void BuildBlocks(int look)
    {
      Color shirtColor, skinColor, hairColor;
      switch (look % 3)
      {
        case 0:
          shirtColor = new Color(0.24f, 0.26f, 0.32f); skinColor = new Color(0.96f, 0.76f, 0.6f);
          hairColor = new Color(0.36f, 0.22f, 0.12f); break;
        case 1:
          shirtColor = new Color(0.25f, 0.5f, 0.72f); skinColor = new Color(0.88f, 0.66f, 0.5f);
          hairColor = new Color(0.18f, 0.12f, 0.09f); break;
        default:
          shirtColor = new Color(0.93f, 0.9f, 0.86f); skinColor = new Color(0.82f, 0.58f, 0.42f);
          hairColor = new Color(0.5f, 0.3f, 0.14f); break;
      }

      var shirt = _env.SharedMaterial(shirtColor, 0.15f);
      var skin = _env.SharedMaterial(skinColor, 0.2f);
      var hair = _env.SharedMaterial(hairColor, 0.25f);
      var dark = _env.SharedMaterial(new Color(0.16f, 0.17f, 0.2f), 0.3f);
      var white = _env.SharedMaterial(Color.white, 0.3f);
      var lips = _env.SharedMaterial(new Color(0.72f, 0.3f, 0.3f), 0.3f);

      Box("Legs", _body, new Vector3(0f, -0.9f, 0f), new Vector3(0.8f, 1.2f, 0.4f), dark);
      Box("Torso", _body, new Vector3(0f, 0.3f, 0f), new Vector3(1.15f, 1.3f, 0.55f), shirt);
      Ball("Shoulders", _body, new Vector3(0f, 0.95f, 0f), new Vector3(1.35f, 0.65f, 0.6f), shirt);
      for (var side = -1; side <= 1; side += 2)
      {
        Ball("Arm", _body, new Vector3(side * 0.66f, 0.45f, 0f), new Vector3(0.34f, 1.1f, 0.4f), shirt);
        Ball("Hand", _body, new Vector3(side * 0.68f, -0.08f, -0.05f), Vector3.one * 0.26f, skin);
      }
      Box("Neck", _body, new Vector3(0f, 1.28f, 0f), new Vector3(0.3f, 0.3f, 0.3f), skin);

      // Dau dat trong 1 doi tuong rieng de lac dau duoc
      _head = Child("Head", _body, new Vector3(0f, HeadY, 0f));
      Ball("Face", _head, Vector3.zero, new Vector3(0.95f, 1.05f, 0.9f), skin);
      for (var side = -1; side <= 1; side += 2)
      {
        Ball("EyeWhite", _head, new Vector3(side * 0.18f, 0.04f, -0.42f), new Vector3(0.19f, 0.16f, 0.08f), white);
        Ball("Pupil", _head, new Vector3(side * 0.18f, 0.04f, -0.47f), Vector3.one * 0.085f, dark);
        var brow = Box("Brow", _head, new Vector3(side * 0.19f, 0.18f, -0.45f), new Vector3(0.2f, 0.045f, 0.05f), hair);
        if (side < 0) _browLeft = brow; else _browRight = brow;
        Ball("Ear", _head, new Vector3(side * 0.48f, 0f, 0f), new Vector3(0.14f, 0.24f, 0.16f), skin);
      }
      Ball("Nose", _head, new Vector3(0f, -0.09f, -0.46f), new Vector3(0.13f, 0.17f, 0.13f), skin);
      _mouth = Box("Mouth", _head, new Vector3(0f, -0.27f, -0.42f), new Vector3(0.24f, 0.055f, 0.06f), lips);
      Ball("HairTop", _head, new Vector3(0f, 0.34f, 0.05f), new Vector3(1.04f, 0.62f, 1.0f), hair);
      Ball("HairBack", _head, new Vector3(0f, 0.05f, 0.18f), new Vector3(1.02f, 0.95f, 0.75f), hair);

      if (look % 3 == 2) // toc dai
      {
        for (var side = -1; side <= 1; side += 2)
          Ball("HairSide", _head, new Vector3(side * 0.47f, -0.3f, 0.05f), new Vector3(0.36f, 1.25f, 0.55f), hair);
      }
      if (look % 3 == 1) // kinh + rau
      {
        for (var side = -1; side <= 1; side += 2)
        {
          Box("GlassTop", _head, new Vector3(side * 0.19f, 0.13f, -0.51f), new Vector3(0.27f, 0.035f, 0.03f), dark);
          Box("GlassBottom", _head, new Vector3(side * 0.19f, -0.06f, -0.51f), new Vector3(0.27f, 0.035f, 0.03f), dark);
          Box("GlassSide", _head, new Vector3(side * 0.32f, 0.035f, -0.51f), new Vector3(0.035f, 0.22f, 0.03f), dark);
        }
        Box("GlassBridge", _head, new Vector3(0f, 0.09f, -0.51f), new Vector3(0.12f, 0.03f, 0.03f), dark);
        Ball("Beard", _head, new Vector3(0f, -0.38f, -0.22f), new Vector3(0.62f, 0.34f, 0.45f), hair);
      }
    }

    // Dat model nhan vat: phong theo CHIEU CAO, chan cham via he, quay mat ve phia nguoi choi
    private bool TryBuildModel(ModelSlot slot)
    {
      if (slot == null || !slot.HasModel) return false;

      var model = Instantiate(slot.Prefab, _body, false).transform;
      model.localPosition = Vector3.zero;
      model.localRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(slot.Rotation) *
                            slot.Prefab.transform.localRotation;

      foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);

      var renderers = model.GetComponentsInChildren<Renderer>();
      var height = 0f;
      var bounds = new Bounds();
      if (renderers.Length > 0)
      {
        bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        height = bounds.size.y;
      }
      if (height < 1e-5f)
      {
        Debug.LogWarning("CustomerView: model '" + slot.Prefab.name + "' khong dung duoc, ve khach ghep khoi.");
        Destroy(model.gameObject);
        return false;
      }

      var scale = ModelHeight * slot.EffectiveWidthScale / height;
      // Tam cua khung bao tinh theo the gioi, doi ve toa do cua _body truoc khi phong
      var offset = bounds.center - _body.position;
      model.localScale = slot.Prefab.transform.localScale * scale;
      model.localPosition = new Vector3(-offset.x * scale, ModelFeetY + (bounds.extents.y - offset.y) * scale,
        -offset.z * scale);

      // Di bo that: dung clip co san, hoac vung tay chan theo xuong, hoac chi nghieng nguoi
      _walker = model.gameObject.AddComponent<WalkAnimator>();
      _walker.Initialize(model, _body, slot.Prefab.name, 4f, 3f, true);
      return true;
    }

    public void WalkTo(float x) => _targetX = x;

    // Dang xep hang phia sau: bong bong "..."
    public void ShowQueued()
    {
      ClearBubble();
      _env.AddWorldText(_content, "...", new Vector3(0f, 0.05f, -0.06f), 0.07f, new Color(0.3f, 0.3f, 0.35f));
    }

    // Den luot: ve burger muon mua (duoi len tren) + mon phu + thanh kien nhan
    public void ShowOrder(IReadOnlyList<IngredientType> order)
    {
      ClearBubble();
      Mood = CustomerMood.Waiting;
      _moodIcon?.SetMood(CustomerMood.Waiting);
      BuildBurger(_content, order, new Vector3(0.01f, 0f, 0f), 0.48f, 0.9f);
      ShowSides();

      _patienceBar = Box("Patience", _content, new Vector3(0.31f, 0f, -0.06f), new Vector3(0.08f, 0.9f, 0.02f),
        _env.SharedMaterial(new Color(0.3f, 0.8f, 0.25f), 0.2f));
      _patienceRenderer = _patienceBar.GetComponent<Renderer>();
      SetPatience(1f);
    }

    // Mon phu cua don hien tai (hoi OrderManager, nen khong can doi CustomerQueueManager)
    private void ShowSides()
    {
      var orders = FindFirstObjectByType<OrderManager>();
      if (orders == null || orders.CurrentSides.Count == 0) return;

      var sides = orders.CurrentSides;
      SetBubbleTall(true);
      for (var i = 0; i < sides.Count; i++)
      {
        var holder = Child("Side", _content, new Vector3((i - (sides.Count - 1) * 0.5f) * 0.34f, -0.88f, -0.08f));
        SideVisuals.Build(sides[i], holder, _env.SharedMaterial, 0.5f, false);
      }
    }

    // Bong bong cao hon khi co them hang mon phu o duoi
    private void SetBubbleTall(bool tall)
    {
      if (_bubbleBack == null) return;
      _bubbleBack.localScale = tall ? new Vector3(0.8f, 1.5f, 0.05f) : new Vector3(0.8f, 1.05f, 0.05f);
      _bubbleBack.localPosition = tall ? new Vector3(0f, -0.225f, 0f) : Vector3.zero;
    }

    // fraction: 1 = con nhieu thoi gian, 0 = het
    public void SetPatience(float fraction)
    {
      if (_patienceBar == null) return;
      fraction = Mathf.Clamp01(fraction);
      var height = 0.9f * Mathf.Max(0.03f, fraction);
      _patienceBar.localScale = new Vector3(0.08f, height, 0.02f);
      _patienceBar.localPosition = new Vector3(0.31f, -0.45f + height * 0.5f, -0.06f);

      var color = fraction > 0.5f ? new Color(0.3f, 0.8f, 0.25f)
        : fraction > 0.25f ? new Color(0.98f, 0.72f, 0.1f) : new Color(0.9f, 0.2f, 0.18f);
      _patienceRenderer.sharedMaterial = _env.SharedMaterial(color, 0.2f);
      SetFace(fraction > 0.25f ? CustomerMood.Waiting : CustomerMood.Impatient);
    }

    // Phan ung khi giao mon / het gio. burger != null nghia la khach nhan duoc mon va cam ve.
    public void React(CustomerMood mood, string message, IReadOnlyList<IngredientType> burger)
    {
      ClearBubble();
      SetFace(mood);
      var color = mood == CustomerMood.Happy ? new Color(0.15f, 0.6f, 0.15f)
        : mood == CustomerMood.Neutral ? new Color(0.75f, 0.5f, 0.05f) : new Color(0.8f, 0.15f, 0.12f);
      _env.AddWorldText(_content, message, new Vector3(0f, 0f, -0.06f), 0.026f, color);
      if (burger != null) BuildBurger(_held, burger, Vector3.zero, 0.6f, 0.75f);
    }

    public void HideBubble() => _bubble.gameObject.SetActive(false);

    // Dung cho lau qua trong hang nen bo ve (khong lien quan den don dang lam)
    public void GiveUp(string message)
    {
      ClearBubble();
      SetFace(CustomerMood.Unhappy);
      _env.AddWorldText(_content, message, new Vector3(0f, 0f, -0.06f), 0.026f, new Color(0.8f, 0.15f, 0.12f));
    }

    private void Update()
    {
      var position = transform.position;
      var previousX = position.x;
      var walking = Mathf.Abs(position.x - _targetX) > 0.001f;
      position.x = Mathf.MoveTowards(position.x, _targetX, WalkSpeed * Time.deltaTime);
      transform.position = position;

      _moodTime += Time.deltaTime;
      var t = Time.time + _phase;

      float lift;
      var headTurn = 0f;
      if (walking) lift = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.14f;
      else if (Mood == CustomerMood.Happy) lift = Mathf.Abs(Mathf.Sin(_moodTime * 8f)) * 0.25f;
      else lift = Mathf.Sin(t * 2f) * 0.02f;

      if (Mood == CustomerMood.Unhappy) headTurn = Mathf.Sin(_moodTime * 12f) * 18f;
      else if (Mood == CustomerMood.Impatient) headTurn = Mathf.Sin(t * 5f) * 9f;

      // Dang di thi quay than theo huong di (sang trai = +90, sang phai = -90), toi noi thi quay lai nhin nguoi choi
      var walkYaw = walking ? (_targetX < previousX ? 90f : -90f) : 0f;
      _facingYaw = Mathf.MoveTowardsAngle(_facingYaw, walkYaw, 600f * Time.deltaTime);

      _body.localPosition = new Vector3(0f, lift, 0f);
      if (_head != null)
      {
        _head.localEulerAngles = new Vector3(0f, headTurn, 0f);
        _body.localEulerAngles = new Vector3(0f, _facingYaw, 0f);
      }
      else
      {
        _body.localEulerAngles = new Vector3(0f, _facingYaw + headTurn, 0f); // model: xoay ca nguoi vi khong tach rieng dau
      }

      if (_walker != null)
      {
        _walker.Walking = walking;
        _walker.Speed = WalkSpeed;
      }
    }

    // Doi net mat: mieng va long may
    private void SetFace(CustomerMood mood)
    {
      if (mood == Mood) return;
      Mood = mood;
      _moodTime = 0f;
      _moodIcon?.SetMood(mood); // icon cam xuc hoat dong ca voi khach model
      if (_mouth == null) return; // khach dung model: khong doi net mat

      var angry = mood == CustomerMood.Unhappy || mood == CustomerMood.Impatient;
      _browLeft.localEulerAngles = new Vector3(0f, 0f, angry ? -18f : 0f);
      _browRight.localEulerAngles = new Vector3(0f, 0f, angry ? 18f : 0f);
      _mouth.localScale = mood == CustomerMood.Happy ? new Vector3(0.32f, 0.14f, 0.06f)
        : angry ? new Vector3(0.16f, 0.04f, 0.06f) : new Vector3(0.24f, 0.055f, 0.06f);
    }

    private void ClearBubble()
    {
      _bubble.gameObject.SetActive(true);
      SetBubbleTall(false);
      _patienceBar = null;
      for (var i = _content.childCount - 1; i >= 0; i--) Destroy(_content.GetChild(i).gameObject);
    }

    // Burger mini ghep tu CHINH model nguyen lieu dang dung tren ban, xep tu duoi len.
    // Lop nao chua gan model thi ve khoi mau thay the. Tu thu nho cho vua chieu cao maxHeight.
    private void BuildBurger(Transform parent, IReadOnlyList<IngredientType> layers, Vector3 center, float width,
      float maxHeight)
    {
      var stack = Child("MiniBurger", parent, center);
      // Nga ve phia camera de nhin ngang, thay ro tung lop (camera dang cui xuong)
      stack.localEulerAngles = new Vector3(12f, 0f, 0f);
      // Lui ra truoc bong bong de model (co be day) khong lun vao nen trang
      stack.localPosition = center + new Vector3(0f, 0f, -width * 0.5f);

      const float gap = 0.012f;     // khe ho nho giua cac lop cho de phan biet
      const float minStep = 0.06f;  // lop rat mong (pho mai, rau) van phai nhin thay duoc
      var height = 0f;
      for (var i = 0; i < layers.Count; i++)
      {
        var layer = Child("Layer", stack, Vector3.zero);
        var thickness = BuildLayer(layer, layers[i], width);
        var step = Mathf.Max(minStep, thickness + gap);
        layer.localPosition = new Vector3(0f, height + step * 0.5f, 0f);
        height += step;
      }

      var scale = height > maxHeight ? maxHeight / height : 1f;
      stack.localScale = Vector3.one * scale;
      // Dua tam chong burger ve dung diem center
      stack.localPosition += stack.localRotation * new Vector3(0f, -height * scale * 0.5f, 0f);
    }

    // Ve mot lop vao trong "holder" (tam o giua). Tra ve do day cua lop.
    private float BuildLayer(Transform holder, IngredientType type, float width)
    {
      var slot = _ingredientModel != null ? _ingredientModel(type) : null;
      if (slot != null && slot.HasModel && ModelFit.Fit(slot, holder, width, out var size) != null)
      {
        foreach (var r in holder.GetComponentsInChildren<Renderer>())
          r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return size.y;
      }

      var material = _env.SharedMaterial(LayerColor(type), 0.3f);
      var thickness = type == IngredientType.TopBun ? 0.16f : 0.1f;
      var shape = type == IngredientType.TopBun ? PrimitiveType.Sphere : PrimitiveType.Cube;
      Part(shape, "Block", holder, Vector3.zero, new Vector3(width, thickness, 0.2f), material);
      return thickness;
    }

    private static Color LayerColor(IngredientType type)
    {
      switch (type)
      {
        case IngredientType.Patty: return new Color(0.33f, 0.16f, 0.08f);
        case IngredientType.Cheese: return new Color(1f, 0.8f, 0.1f);
        case IngredientType.Lettuce: return new Color(0.3f, 0.75f, 0.2f);
        case IngredientType.Tomato: return new Color(0.85f, 0.15f, 0.1f);
        case IngredientType.BottomBun: return new Color(0.87f, 0.62f, 0.28f);
        default: return new Color(0.95f, 0.7f, 0.32f);
      }
    }

    private static Transform Child(string childName, Transform parent, Vector3 localPosition)
    {
      var t = new GameObject(childName).transform;
      t.SetParent(parent, false);
      t.localPosition = localPosition;
      return t;
    }

    private static Transform Box(string partName, Transform parent, Vector3 position, Vector3 size, Material material)
      => Part(PrimitiveType.Cube, partName, parent, position, size, material);

    private static Transform Ball(string partName, Transform parent, Vector3 position, Vector3 size, Material material)
      => Part(PrimitiveType.Sphere, partName, parent, position, size, material);

    // Hinh trang tri: bo collider de khong can vat nguoi choi dang cam
    private static Transform Part(PrimitiveType type, string partName, Transform parent, Vector3 position, Vector3 size,
      Material material)
    {
      var go = GameObject.CreatePrimitive(type);
      go.name = partName;
      var collider = go.GetComponent<Collider>();
      if (collider != null) Destroy(collider);

      var t = go.transform;
      t.SetParent(parent, false);
      t.localPosition = position;
      t.localScale = size;
      go.GetComponent<Renderer>().sharedMaterial = material;
      return t;
    }
  }
}
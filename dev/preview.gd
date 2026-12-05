extends Node2D
## Animation previewer. Press Play (F5) in Godot, then click an animation.
## "-- --character=middle" previews AngelsOfDelusion/animations/angel_middle instead of angel_front.
## With "-- --sheet=<folder>" it saves a strip of frames per animation instead, then quits.
## With "-- --pose=<animation>@<seconds> --out=<file.png>" it saves one frame at full art size on
## white, for painting over (inpainting), and prints the [poses] entry for rig/rig.toml. Options:
##   --size=1024x1024   image size          --ground=270,1250   where her ground point goes
##   --hide=bolt,bow    parts to leave out

const FRAMES := 8

@onready var character: Node2D = $AngelFront
@onready var sprite: SpineSprite = $AngelFront/Visuals


func _ready() -> void:
	var who := option("character", "front")
	if who != "front":
		sprite.skeleton_data_res = load("res://AngelsOfDelusion/animations/angel_%s_skel_data.tres" % who)
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--pose="):
			await save_pose()
			get_tree().quit()
			return
		if arg.begins_with("--sheet="):
			await save_sheets(arg.trim_prefix("--sheet="))
			get_tree().quit()
			return
	var list := VBoxContainer.new()
	list.position = Vector2(40, 40)
	add_child(list)
	for anim in sprite.get_skeleton().get_data().get_animations():
		var button := Button.new()
		button.text = anim.get_name()
		button.pressed.connect(play.bind(anim.get_name()))
		list.add_child(button)
	play("idle_loop")
	list.add_child(Label.new())
	list.get_child(-1).text = "Run with -- --character=middle for the second Angel"


func play(anim: String) -> void:
	var state := sprite.get_animation_state()
	var loops := anim.ends_with("_loop")
	state.set_animation(anim, loops, 0)
	if not loops and anim != "die":
		state.add_animation("idle_loop", 0.0, true, 0)


func save_sheets(folder: String) -> void:
	for anim in sprite.get_skeleton().get_data().get_animations():
		var strip := Image.create(FRAMES * 480, 480, false, Image.FORMAT_RGBA8)
		sprite.get_animation_state().set_animation(anim.get_name(), false, 0)
		var start := Time.get_ticks_msec()
		for i in FRAMES:
			var at: float = anim.get_duration() * i / (FRAMES - 1)
			while (Time.get_ticks_msec() - start) / 1000.0 < at:
				await get_tree().process_frame
			await RenderingServer.frame_post_draw
			var shot := get_viewport().get_texture().get_image()
			shot.convert(Image.FORMAT_RGBA8)
			var origin := character.get_global_transform_with_canvas().origin
			strip.blit_rect(shot, Rect2i(int(origin.x) - 220, int(origin.y) - 430, 480, 480), Vector2i(i * 480, 0))
		strip.save_png(folder.path_join(anim.get_name() + ".png"))


func option(name: String, default: String) -> String:
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--%s=" % name):
			return arg.get_slice("=", 1)
	return default


func save_pose() -> void:
	var anim := option("pose", "idle_loop@0").get_slice("@", 0)
	var time := option("pose", "idle_loop@0").get_slice("@", 1).to_float()
	var size := option("size", "1024x1024").split("x")
	var ground := option("ground", "270,1250").split(",")
	var view := SubViewport.new()
	view.size = Vector2i(size[0].to_int(), size[1].to_int())
	view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	add_child(view)
	var back := ColorRect.new()
	back.color = Color.WHITE
	back.size = Vector2(view.size)
	view.add_child(back)
	var posed := SpineSprite.new()
	posed.skeleton_data_res = sprite.skeleton_data_res
	posed.position = Vector2(ground[0].to_float(), ground[1].to_float())
	view.add_child(posed)
	var hidden := option("hide", "").split(",", false)
	# Re-hide after every update, since animations can set a part's transparency themselves.
	posed.world_transforms_changed.connect(func(_sprite):
		for part in hidden:
			posed.get_skeleton().find_slot(part).set_color(Color(1, 1, 1, 0)))
	var entry := posed.get_animation_state().set_animation(anim, false, 0)
	entry.set_track_time(time)
	entry.set_time_scale(0.0)
	await get_tree().create_timer(3.0).timeout  # let the cloth settle
	await RenderingServer.frame_post_draw
	var out := option("out", "pose.png")
	view.get_texture().get_image().save_png(out)
	var bones := []
	for bone in posed.get_skeleton().get_bones():
		bones.append("%s = [%.3f, %.3f, %.3f]" % [bone.get_data().get_bone_name(), bone.get_world_x(), -bone.get_world_y(), -bone.get_world_rotation_x()])
	print("Saved %s. Add this to rig/rig.toml, renaming <name>:" % out)
	print("[poses.<name>]
canvas = [%s, %s]
ground = [%s, %s]
bones = { %s }" % [size[0], size[1], ground[0], ground[1], ", ".join(bones)])

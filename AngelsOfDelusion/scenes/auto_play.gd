extends SpineSprite
## Plays one looping animation as soon as the scene opens.

@export var animation := "idle_loop"


func _ready() -> void:
	get_animation_state().set_animation(animation, true, 0)

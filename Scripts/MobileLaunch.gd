extends Node

@export var ClientScene: PackedScene

func _ready() -> void:
	# Only run deeplink logic on mobile platforms
	if OS.has_feature("mobile"):
		var deeplink = get_parent().get_node_or_null("Deeplink")
		if deeplink:
			deeplink.initialize()
		else:
			print("[LaunchMobile] Deeplink node not found. Skipping initialization.")
	else:
		print("[LaunchMobile] Non-mobile platform detected. Skipping Deeplink logic.")


func DeepLinkRecieved(url: String) -> void:
	# Only process deeplink on mobile platforms
	if not OS.has_feature("mobile"):
		print("[LaunchMobile] Non-mobile platform detected. Ignoring DeepLink.")
		return

	# Manual URL parsing
	var authentication: String = ""
	if url.find("://") != -1:
		# Remove scheme (e.g., "myapp://")
		var parts = url.split("://", false)
		if parts.size() > 1:
			var host_and_path = parts[1]
			# Get host only (everything before first '/')
			var host_parts = host_and_path.split("/", false)
			authentication = host_parts[0]
	else:
		# fallback: just take the full string
		authentication = url

	var label = get_node_or_null("Label")
	if label:
		label.text = "RECEIVED"

	if authentication == "":
		if label:
			label.text = "RETURNED!!"
		return

	# Pass auth to parent Launch node
	var launch_node = get_parent()
	if launch_node.has_method("AddMobileAuth"):
		launch_node.AddMobileAuth(authentication)
	else:
		push_error("[LaunchMobile] Parent node does not implement AddMobileAuth!")

	# Switch to ClientScene safely
	if ClientScene:
		get_tree().call_deferred("change_scene_to_packed", ClientScene)
	else:
		push_error("[LaunchMobile] ClientScene is null, cannot switch scene.")
# Assets/Scenes/Testing/MatchmakingManager.cs Scripts/Client/Managers/MatchmakingManager.cs Scripts/Server/Managers/MatchmakingManager.cs
